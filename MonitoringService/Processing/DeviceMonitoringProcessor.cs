using System.Text.Json;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MonitoringService.Contracts;
using MonitoringService.Models;
using MonitoringService.Persistence;

namespace MonitoringService.Processing;

public sealed class DeviceMonitoringProcessor(
    IDeviceMonitoringStore store,
    ILogger<DeviceMonitoringProcessor> logger)
{
    public async Task ProcessDeviceChangedAsync(
        DeviceChangedMessage message,
        CancellationToken cancellationToken)
    {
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

    public async Task ProcessMonitoringAsync(
        MonitoringMessage message,
        CancellationToken cancellationToken)
    {
        if (message.DeviceId == Guid.Empty || message.Values is null)
            throw new InvalidDataException("Monitoring message is missing required fields.");

        var document = await store.FindAsync(message.DeviceId, cancellationToken);
        if (document is null)
        {
            logger.LogWarning(
                "Skipping monitoring message for unknown device {DeviceId}.",
                message.DeviceId
            );
            return;
        }

        if (!document.MonitoringProfiles.TryGetValue(document.ActiveMonitoringProfileCode, out var profile))
        {
            logger.LogWarning(
                "Skipping monitoring message for device {DeviceId}: no active monitoring profile is stored.",
                message.DeviceId
            );
            return;
        }

        var supportedSignals = profile.Signals.ToHashSet(StringComparer.Ordinal);
        var acceptedValues = new List<MonitoringEntry>();
        foreach (var value in message.Values)
        {
            if (string.IsNullOrWhiteSpace(value.SignalName) ||
                value.Value.ValueKind is JsonValueKind.Undefined ||
                value.Timestamp == default)
            {
                logger.LogWarning(
                    "Skipping invalid monitoring value for device {DeviceId}.",
                    message.DeviceId
                );
                continue;
            }

            if (!supportedSignals.Contains(value.SignalName))
            {
                logger.LogWarning(
                    "Skipping unsupported signal {SignalName} for device {DeviceId} and profile {MonitoringProfileCode}.",
                    value.SignalName,
                    message.DeviceId,
                    document.ActiveMonitoringProfileCode
                );
                continue;
            }

            acceptedValues.Add(new MonitoringEntry
            {
                SignalName = value.SignalName,
                Value = ToBsonValue(value.Value),
                Timestamp = value.Timestamp.UtcDateTime
            });
        }

        if (acceptedValues.Count == 0)
            return;

        profile.MonitoringEntries.AddRange(acceptedValues);
        await store.SaveAsync(document, cancellationToken);
    }

    private static BsonValue ToBsonValue(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.Object => new BsonDocument(
                value.EnumerateObject().Select(property =>
                    new BsonElement(property.Name, ToBsonValue(property.Value)))),
            JsonValueKind.Array => new BsonArray(value.EnumerateArray().Select(ToBsonValue)),
            JsonValueKind.String => new BsonString(value.GetString()!),
            JsonValueKind.Number => ToBsonNumber(value),
            JsonValueKind.True => BsonBoolean.True,
            JsonValueKind.False => BsonBoolean.False,
            JsonValueKind.Null => BsonNull.Value,
            _ => throw new InvalidDataException($"Unsupported JSON value kind: {value.ValueKind}.")
        };

    private static BsonValue ToBsonNumber(JsonElement value)
    {
        if (value.TryGetInt32(out var int32))
            return new BsonInt32(int32);
        if (value.TryGetInt64(out var int64))
            return new BsonInt64(int64);
        if (decimal.TryParse(
                value.GetRawText(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var decimalValue))
            return new BsonDecimal128(Decimal128.Parse(decimalValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        return new BsonDouble(value.GetDouble());
    }
}
