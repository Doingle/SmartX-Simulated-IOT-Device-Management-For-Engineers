namespace SmartX.Api.Data;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data.Entities;

/// <summary>
/// entity framework database context for the SmartX telemetry platform
/// </summary>
public class SmartXDbContext : DbContext
{
    #region Properties

    public DbSet<LocationNodeEntity> LocationNodes { get; set; } = null!;
    public DbSet<SensorEntity> Sensors { get; set; } = null!;
    public DbSet<TelemetryRecordEntity> TelemetryRecords { get; set; } = null!;
    public DbSet<AttachmentEntity> Attachments { get; set; } = null!;
    public DbSet<CommandEntity> Commands { get; set; } = null!;
    public DbSet<CommandChangeEntity> CommandChanges { get; set; } = null!;
    public DbSet<ActionEventEntity> ActionEvents { get; set; } = null!;

    #endregion

    #region Constructors

    /// <summary>
    /// initialises a new instance of SmartXDbContext with specified options
    /// </summary>
    public SmartXDbContext(DbContextOptions<SmartXDbContext> options)
        : base(options)
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method configures entity relationships constraints, indexes for the sqlite db
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<LocationNodeEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.HasOne(e => e.Parent)
                  .WithMany(e => e.Children)
                  .HasForeignKey(e => e.ParentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SensorEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.MacAddress).IsUnique();
            entity.Property(e => e.MacAddress).IsRequired();
            entity.Property(e => e.DisplayName).IsRequired();
            entity.HasOne(e => e.LocationNode)
                  .WithMany()
                  .HasForeignKey(e => e.LocationNodeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TelemetryRecordEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.SensorId, e.TimestampUtc });
            entity.HasOne(e => e.Sensor)
                  .WithMany()
                  .HasForeignKey(e => e.SensorId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AttachmentEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Sensor)
                  .WithMany()
                  .HasForeignKey(e => e.SensorId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CommandEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Label).IsRequired();
            entity.HasMany(e => e.Changes)
                  .WithOne(e => e.Command)
                  .HasForeignKey(e => e.CommandId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CommandChangeEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CommandId);
        });

        modelBuilder.Entity<ActionEventEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired();
            entity.Property(e => e.Label).IsRequired();
            entity.HasIndex(e => e.OccurredUtc);
        });

    }

    #endregion
}
