namespace SmartX.Api;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Configuration;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Endpoints;
using SmartX.Api.Seeding;
using SmartX.Api.Services;
using SmartX.Core.Enums;

public class Program
{
    #region Methods

    //------------------------------
    public static void Main(string[] args)
    {

        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        //localhost:5219
        builder.WebHost.UseUrls("http://localhost:5219");

        builder.Services.Configure<AttachmentOptions>(builder.Configuration.GetSection("Attachments"));
        AttachmentOptions attachmentOpts = builder.Configuration.GetSection("Attachments").Get<AttachmentOptions>() ?? new AttachmentOptions();
        ValidateEncryptionKey(attachmentOpts.EncryptionKey);

        builder.Services.AddDbContext<SmartXDbContext>(options =>
        {
            options.UseSqlite("Data Source=smartx.db");
        });

        // registed services
        builder.Services.AddSingleton<ISimulationClock, SimulationClock>();
        builder.Services.AddScoped<ILocationTreeService, LocationTreeService>();
        builder.Services.AddScoped<ITelemetryIngestionService, TelemetryIngestionService>();
        builder.Services.AddHostedService<TelemetrySeederService>();

        WebApplication app = builder.Build();

        InitializeDatabase(app);

        app.MapLocationEndpoints();
        app.MapSensorEndpoints();
        app.MapTelemetryEndpoints();
        app.MapAttachmentEndpoints();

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
        ISimulationClock clock = scope.ServiceProvider.GetRequiredService<ISimulationClock>();

        dbContext.Database.EnsureCreated();
        SchemaReconciler.ReconcileAsync(dbContext).GetAwaiter().GetResult();

        // this check ensures that the seeding and backfill only occurs once, on the first run of the application
        bool hasLocations = dbContext.LocationNodes.Any();
        // if there are no locations, then seed locations, sensors + backfill telemetry history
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

            // seed sensors
            List<SensorEntity> sensors = new List<SensorEntity>
            {
                new SensorEntity { Id = SeedNarrative.SensorAmbientTemp3, MacAddress = "AA:BB:CC:00:00:01", DisplayName = "Ambient Temp - Pack Station 3", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Float, Unit = "degrees C", LocationNodeId = 5 },
                new SensorEntity { Id = SeedNarrative.SensorAmbientTemp1, MacAddress = "AA:BB:CC:00:00:02", DisplayName = "Ambient Temp - Pack Station 1", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Float, Unit = "degrees C", LocationNodeId = 3 },
                new SensorEntity { Id = SeedNarrative.SensorHumidity, MacAddress = "AA:BB:CC:00:00:03", DisplayName = "Humidity - Packing Floor", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Float, Unit = "percent", LocationNodeId = 2 },
                new SensorEntity { Id = SeedNarrative.SensorFootTraffic, MacAddress = "AA:BB:CC:00:00:04", DisplayName = "Foot Traffic - Packing Floor", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Int, Unit = "count", LocationNodeId = 2 },
                new SensorEntity { Id = SeedNarrative.SensorMotorPower, MacAddress = "AA:BB:CC:00:00:05", DisplayName = "Conveyor Motor Power - Segment B", Category = SensorCategory.PowerConsumption, ValueKind = TelemetryValueKind.Int, Unit = "Watts", LocationNodeId = 8 },
                new SensorEntity { Id = SeedNarrative.SensorStationPower, MacAddress = "AA:BB:CC:00:00:06", DisplayName = "Station Power - Pack Station 3", Category = SensorCategory.PowerConsumption, ValueKind = TelemetryValueKind.Int, Unit = "Watts", LocationNodeId = 5 },
                new SensorEntity { Id = SeedNarrative.SensorGateValve, MacAddress = "AA:BB:CC:00:00:07", DisplayName = "Gate Valve - Segment B", Category = SensorCategory.Actuator, ValueKind = TelemetryValueKind.Bool, Unit = "open/closed", LocationNodeId = 8 },
                new SensorEntity { Id = SeedNarrative.SensorSortingArm, MacAddress = "AA:BB:CC:00:00:08", DisplayName = "Sorting Arm - Segment A", Category = SensorCategory.Actuator, ValueKind = TelemetryValueKind.Bool, Unit = "triggered/idle", LocationNodeId = 7 },
                new SensorEntity { Id = SeedNarrative.SensorPackingSpeed, MacAddress = "AA:BB:CC:00:00:09", DisplayName = "Packing Speed - Pack Station 3", Category = SensorCategory.PerformanceMetric, ValueKind = TelemetryValueKind.Int, Unit = "items/hour", LocationNodeId = 5 },
                new SensorEntity { Id = SeedNarrative.SensorFulfillmentTime, MacAddress = "AA:BB:CC:00:00:0A", DisplayName = "Fulfillment Time - Dispatch Lane 1", Category = SensorCategory.PerformanceMetric, ValueKind = TelemetryValueKind.Float, Unit = "seconds", LocationNodeId = 10 },
                new SensorEntity { Id = SeedNarrative.SensorFulfillmentSuccess, MacAddress = "AA:BB:CC:00:00:0B", DisplayName = "Fulfillment Success - Dispatch Lane 1", Category = SensorCategory.PerformanceMetric, ValueKind = TelemetryValueKind.Bool, Unit = "pass/fail", LocationNodeId = 10 }
            };
            dbContext.Sensors.AddRange(sensors);
            dbContext.SaveChanges();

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
        // if locations exist, seeding and backfill has occured, skip and advance clock
        else
        {
            DateTime latest = dbContext.TelemetryRecords.Max(r => (DateTime?)r.TimestampUtc) ?? DateTime.UtcNow;
            clock.Advance(latest);
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\