namespace MonitoringService.Contracts;

public sealed record DeviceChangedMessage(
    string EventType,
    Guid DeviceId,
    string MonitoringProfileCode,
    string[] Signals);
