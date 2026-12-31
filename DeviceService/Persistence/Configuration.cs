using DeviceService.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeviceService.Persistence
{
    public static class Configuration
    {
        public static IServiceCollection ConfigureDbContext(this IServiceCollection services)
            => services
                .AddTransient(sp =>
                    sp.GetRequiredService<DeviceDbContext>().Set<Device>().AsNoTracking()
                );


        public static void SetupDevicesModel(this ModelBuilder modelBuilder)
        {
            var device = modelBuilder.Entity<Device>();

            device
                .Property(e => e.Id)
                .HasConversion(
                    typed => typed.Value,
                    plain => new DeviceId(plain)
                );

            device.OwnsOne(e => e.DeviceProfile);
            device.Property(e => e.MonitoringProfileCode).IsRequired().HasMaxLength(200);
            device.HasOne(e => e.MonitoringProfile)
                .WithMany()
                .HasForeignKey(e => e.MonitoringProfileCode)
                .OnDelete(DeleteBehavior.Restrict);

            var monitoringProfile = modelBuilder.Entity<MonitoringProfile>();
            monitoringProfile.HasKey(profile => profile.Code);
            monitoringProfile.Property(profile => profile.Code).HasMaxLength(200);
            monitoringProfile.HasMany(profile => profile.Signals)
                .WithOne()
                .HasForeignKey(signal => signal.MonitoringProfileCode)
                .OnDelete(DeleteBehavior.Cascade);

            var signal = modelBuilder.Entity<MonitoredSignal>();
            signal.HasKey(item => new { item.MonitoringProfileCode, item.Codename });
            signal.Property(item => item.Codename).HasMaxLength(200);
        }
    }
}
