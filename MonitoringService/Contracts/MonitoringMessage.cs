using System.Text.Json;

namespace MonitoringService.Contracts;

public sealed record MonitoringMessage(Guid DeviceId, MonitoringValue[] Values);

public sealed record MonitoringValue(string SignalName, JsonElement Value, DateTimeOffset Timestamp);
