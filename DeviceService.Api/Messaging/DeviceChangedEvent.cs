using DeviceService.Core.Models;

namespace DeviceService.Api.Messaging;

public sealed record DeviceChangedEvent(
    string EventType,
    Guid DeviceId,
    string Name,
    string? Description,
    string DeviceProfile,
    string MonitoringProfileCode,
    IReadOnlyList<string> Signals)
{
    public static DeviceChangedEvent From(string eventType, Device device) =>
        new(
            eventType,
            device.Id.Value,
            device.Name,
            device.Description,
            device.DeviceProfile.Value,
            device.MonitoringProfile.Code,
            device.MonitoringProfile.Signals.Select(signal => signal.Codename).ToArray()
        );
}

public interface IDeviceEventPublisher
{
    Task PublishAsync(DeviceChangedEvent deviceEvent, CancellationToken cancellationToken);
}
