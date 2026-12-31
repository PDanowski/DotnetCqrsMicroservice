using DeviceService.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace DeviceService.Persistence;
public class DeviceDbContext : DbContext
{
    public DeviceDbContext(DbContextOptions<DeviceDbContext> options)
        : base(options)
    {
    }

    public DbSet<MonitoringProfile> MonitoringProfiles => Set<MonitoringProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.SetupDevicesModel();
    }
}