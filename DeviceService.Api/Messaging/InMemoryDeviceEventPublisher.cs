using System.Collections.Concurrent;

namespace DeviceService.Api.Messaging;

public sealed class InMemoryDeviceEventPublisher : IDeviceEventPublisher
{
    private readonly ConcurrentQueue<DeviceChangedEvent> _events = new();

    public IReadOnlyList<DeviceChangedEvent> Events => _events.ToArray();

    public Task PublishAsync(DeviceChangedEvent deviceEvent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _events.Enqueue(deviceEvent);
        return Task.CompletedTask;
    }
}
