using MonitoringService.Contracts;
using MonitoringService.Models;
using MonitoringService.Persistence;

namespace MonitoringService.Commands;

public sealed record ProcessDeviceChangedCommand(DeviceChangedMessage Message);

public sealed class ProcessDeviceChangedCommandHandler(IDeviceMonitoringStore store)
{
    public async Task HandleAsync(
        ProcessDeviceChangedCommand command,
        CancellationToken cancellationToken)
    {
        var message = command.Message;
        if (message.DeviceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(message.MonitoringProfileCode) ||
            message.Signals is null ||
            message.Signals.Any(string.IsNullOrWhiteSpace) ||
            message.EventType is not ("device.created" or "device.updated"))
            throw new InvalidDataException("Device-change message is missing required fields.");

        var document = await store.FindAsync(message.DeviceId, cancellationToken)
            ?? new DeviceMonitoring { DeviceId = message.DeviceId };

        document.ApplyProfile(message.MonitoringProfileCode, message.Signals);
        await store.SaveAsync(document, cancellationToken);
    }
}
