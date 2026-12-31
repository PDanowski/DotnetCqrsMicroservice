using MonitoringService.Models;
using MongoDB.Driver;

namespace MonitoringService.Persistence;

public sealed class MongoDeviceMonitoringStore : IDeviceMonitoringStore
{
    private readonly IMongoCollection<DeviceMonitoring> _documents;

    public MongoDeviceMonitoringStore(IMongoClient mongoClient)
    {
        _documents = mongoClient
            .GetDatabase("monitoring")
            .GetCollection<DeviceMonitoring>("deviceMonitorings");
    }

    public async Task<DeviceMonitoring?> FindAsync(Guid deviceId, CancellationToken cancellationToken) =>
        await _documents.Find(document => document.DeviceId == deviceId).FirstOrDefaultAsync(cancellationToken);

    public Task SaveAsync(DeviceMonitoring document, CancellationToken cancellationToken) =>
        _documents.ReplaceOneAsync(
            current => current.DeviceId == document.DeviceId,
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken
        );
}
