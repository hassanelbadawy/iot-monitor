using Microsoft.EntityFrameworkCore;

namespace IngestService.Data;

public class IotDbContext(DbContextOptions<IotDbContext> options) : DbContext(options)
{
    public DbSet<Reading> Readings => Set<Reading>();
    public DbSet<Alert> Alerts => Set<Alert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Index لتسريع البحث بجهاز وفترة زمنية
        modelBuilder.Entity<Reading>()
            .HasIndex(r => new { r.DeviceId, r.Timestamp });
    }
}