namespace SmartX.Api;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Configuration;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Endpoints;
using SmartX.Api.Realtime;
using SmartX.Api.Seeding;
using SmartX.Api.Services;
using SmartX.Api.Streaming;
using SmartX.Api.Topology;
using SmartX.Core.Analysis;
using SmartX.Core.Commands;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Streaming;
using SmartX.Core.Telemetry;

public class Program
{
    #region Methods

    //------------------------------
    public static void Main(string[] args)
    {

        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        // the listen url defaults to localhost:5219 and can be overridden for docker or smoke runs
        string listenUrl = builder.Configuration["SmartX:ListenUrl"] ?? "http://localhost:5219";
        builder.WebHost.UseUrls(listenUrl);

        builder.Services.Configure<AttachmentOptions>(builder.Configuration.GetSection("Attachments"));
        AttachmentOptions attachmentOpts = builder.Configuration.GetSection("Attachments").Get<AttachmentOptions>() ?? new AttachmentOptions();
        ValidateEncryptionKey(attachmentOpts.EncryptionKey);

        string connectionString = builder.Configuration.GetConnectionString("SmartX") ?? "Data Source=smartx.db";
        builder.Services.AddDbContext<SmartXDbContext>(options =>
        {
            options.UseSqlite(connectionString);
        });

        // registed services
        builder.Services.AddSingleton<ISimulationClock, SimulationClock>();
        builder.Services.AddScoped<ILocationTreeService, LocationTreeService>();
        builder.Services.AddScoped<ITelemetryIngestionService, TelemetryIngestionService>();
        builder.Services.Configure<IngestionOptions>(builder.Configuration.GetSection("Ingestion"));
        builder.Services.Configure<AnomalyThresholdOptions>(builder.Configuration.GetSection("AnomalyThresholds"));
        builder.Services.AddSingleton<DeviceRegistry>();
        builder.Services.AddSingleton<AlertStateTracker>();
        builder.Services.AddSingleton<IngestionQueue<QueuedPacket>>();
        builder.Services.AddSingleton<StreamStatistics>();
        builder.Services.AddSingleton<LiveFeed>();
        builder.Services.AddHostedService<IngestionWorker>();
        builder.Services.AddHostedService<DisconnectMonitorService>();
        builder.Services.AddSingleton<TimelineStore>();
        builder.Services.AddSingleton<CommandHistory>();
        builder.Services.AddScoped<ICommandService, CommandService>();
        builder.Services.AddSingleton<InsightsEngine>();
        builder.Services.AddSingleton<TelemetryHistoryIndex>();
        builder.Services.AddSingleton<TopologyService>();
        builder.Services.AddSignalR();
        builder.Services.AddSingleton<LiveNotifier>();
        builder.Services.AddHostedService<LiveRecheckService>();

        WebApplication app = builder.Build();

        InitializeDatabase(app);

        app.MapLocationEndpoints();
        app.MapSensorEndpoints();
        app.MapTelemetryEndpoints();
        app.MapAttachmentEndpoints();
        app.MapStreamEndpoints();
        app.MapCommandEndpoints();
        app.MapInsightEndpoints();
        app.MapTopologyEndpoints();
        app.MapHub<LiveHub>("/hubs/live");

        app.Run();

    }

    //------------------------------
    // this method validates that the base64 attachment encryption key exists and decodes to exactly 32 bytes
    private static void ValidateEncryptionKey(string keyString)
    {
        // check if the key string is null or whitespace
        if (string.IsNullOrWhiteSpace(keyString))
        {
            throw new InvalidOperationException("attachment encryption key is missing from configuration");
        }

        byte[] keyBytes;
        // decode the base64 string to bytes
        //try catch to ensure robust error handling
        try
        {
            keyBytes = Convert.FromBase64String(keyString);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("invalid base64 attachment encryption key format", ex);
        }

        // check if the decoded byte array is 32 bts
        if (keyBytes.Length != 32)
        {
            throw new InvalidOperationException($"attachment encryption key must be 32 bytes decoded length was {keyBytes.Length} bytes");
        }

    }

    //------------------------------
    // this method executes database schema initialisation initial location and sensor seeding and history backfill before it accepts HTTP requests
    private static void InitializeDatabase(WebApplication app)
    {

        using IServiceScope scope = app.Services.CreateScope();
        SmartXDbContext dbContext = scope.ServiceProvider.GetRequiredService<SmartXDbContext>();
        ITelemetryIngestionService ingestionService = scope.ServiceProvider.GetRequiredService<ITelemetryIngestionService>();
        ILocationTreeService treeService = scope.ServiceProvider.GetRequiredService<ILocationTreeService>();
        ISimulationClock clock = scope.ServiceProvider.GetRequiredService<ISimulationClock>();
        DeviceRegistry registry = scope.ServiceProvider.GetRequiredService<DeviceRegistry>();
        TimelineStore timelines = scope.ServiceProvider.GetRequiredService<TimelineStore>();
        CommandHistory history = scope.ServiceProvider.GetRequiredService<CommandHistory>();

        dbContext.Database.EnsureCreated();
        SchemaReconciler.ReconcileAsync(dbContext).GetAwaiter().GetResult();

        // this check ensures that the location tree is only seeded once, on the first run of the application
        bool hasLocations = dbContext.LocationNodes.Any();
        if (!hasLocations)
        {
            List<LocationNodeEntity> locations = new List<LocationNodeEntity>
            {
                new LocationNodeEntity { Id = 1, Name = "Warehouse East", ParentId = null },
                new LocationNodeEntity { Id = 2, Name = "Packing Floor", ParentId = 1 },
                new LocationNodeEntity { Id = 3, Name = "Pack Station 1", ParentId = 2 },
                new LocationNodeEntity { Id = 4, Name = "Pack Station 2", ParentId = 2 },
                new LocationNodeEntity { Id = 5, Name = "Pack Station 3", ParentId = 2 },
                new LocationNodeEntity { Id = 6, Name = "Receiving", ParentId = 1 },
                new LocationNodeEntity { Id = 7, Name = "Conveyor Segment A", ParentId = 6 },
                new LocationNodeEntity { Id = 8, Name = "Conveyor Segment B", ParentId = 6 },
                new LocationNodeEntity { Id = 9, Name = "Shipping Dock", ParentId = 1 },
                new LocationNodeEntity { Id = 10, Name = "Dispatch Lane 1", ParentId = 9 }
            };
            dbContext.LocationNodes.AddRange(locations);
            dbContext.SaveChanges();
        }

        // this adds any catalogue sensor that is missing so older databases gain the part 2 actuators
        HashSet<Guid> existingSensorIds = new HashSet<Guid>(dbContext.Sensors.Select(s => s.Id));
        HashSet<string> existingMacs = new HashSet<string>(dbContext.Sensors.Select(s => s.MacAddress), StringComparer.OrdinalIgnoreCase);
        List<SensorEntity> catalogue = SeedNarrative.BuildSensorCatalogue();
        for (int i = 0; i < catalogue.Count; i++)
        {
            SensorEntity entry = catalogue[i];
            if (!existingSensorIds.Contains(entry.Id))
            {
                // this if statement skips adding a seeded sensor if its MAC address is already registered to avoid a unique constraint violation
                if (existingMacs.Contains(entry.MacAddress))
                {
                    Console.WriteLine($"skipping seeded sensor {entry.DisplayName} because MAC {entry.MacAddress} already exists");
                    continue;
                }

                dbContext.Sensors.Add(entry);
                existingSensorIds.Add(entry.Id);
                existingMacs.Add(entry.MacAddress);
            }
        }
        dbContext.SaveChanges();

        // the registry must be filled before any telemetry is ingested
        StartupStateLoader.LoadRegistryAsync(dbContext, treeService, registry).GetAwaiter().GetResult();

        // this check ensures that the backfill only occurs when no telemetry history exists yet
        bool hasTelemetry = dbContext.TelemetryRecords.Any();
        if (!hasTelemetry)
        {
            DateTime startTime = DateTime.UtcNow.AddMinutes(-90);
            DateTime lastBackfillTime = startTime;

            // this loop makes a backfill of 90 mins telemetry data, one minute at a time
            for (int tick = 0; tick <= 89; tick++)
            {
                DateTime tickTime = startTime.AddMinutes(tick);
                lastBackfillTime = tickTime;
                List<TelemetryBatchDto> batches = SeedNarrative.GenerateTickBatches(tick, tickTime);
                for (int b = 0; b < batches.Count; b++)
                {
                    ingestionService.IngestAsync(batches[b]).GetAwaiter().GetResult();
                }
            }

            clock.Advance(lastBackfillTime);
        }
        // if telemetry exists, backfill has occured, skip and advance clock
        else
        {
            DateTime latest = dbContext.TelemetryRecords.Max(r => (DateTime?)r.TimestampUtc) ?? DateTime.UtcNow;
            clock.Advance(latest);
        }

        // the timelines, avl history index and the undo stack are rebuilt from the database so a restart keeps them
        StartupStateLoader.LoadTimelinesAsync(dbContext, timelines).GetAwaiter().GetResult();
        TelemetryHistoryIndex historyIndex = scope.ServiceProvider.GetRequiredService<TelemetryHistoryIndex>();
        StartupStateLoader.LoadHistoryAsync(dbContext, historyIndex).GetAwaiter().GetResult();
        StartupStateLoader.RestoreCommandHistoryAsync(dbContext, history).GetAwaiter().GetResult();

        // the action log is seeded once and replayed so suggestions work from the first request
        InsightsEngine insights = scope.ServiceProvider.GetRequiredService<InsightsEngine>();
        ActionHistorySeeder.SeedIfEmptyAsync(dbContext).GetAwaiter().GetResult();
        StartupStateLoader.LoadActionHistoryAsync(dbContext, insights).GetAwaiter().GetResult();

    }

    #endregion
}
//------------------------------EOF------------------------------\\