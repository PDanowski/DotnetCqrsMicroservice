using MonitoringService.Models;

namespace MonitoringService.Persistence;

public interface IDeviceMonitoringStore
{
    Task<DeviceMonitoring?> FindAsync(Guid deviceId, CancellationToken cancellationToken);

    Task SaveAsync(DeviceMonitoring document, CancellationToken cancellationToken);
}
