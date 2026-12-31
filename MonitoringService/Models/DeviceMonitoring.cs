using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Options;

namespace MonitoringService.Models;

public sealed class DeviceMonitoring
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid DeviceId { get; set; }

    [BsonElement("activeMonitoringProfileCode")]
    public string ActiveMonitoringProfileCode { get; set; } = string.Empty;

    [BsonElement("monitoringProfiles")]
    [BsonDictionaryOptions(DictionaryRepresentation.Document)]
    public Dictionary<string, MonitoringProfileState> MonitoringProfiles { get; set; } = new(StringComparer.Ordinal);

    public void ApplyProfile(string code, IEnumerable<string> signals)
    {
        var currentSignals = signals.Distinct(StringComparer.Ordinal).ToList();
        if (MonitoringProfiles.TryGetValue(code, out var profile))
        {
            profile.Signals = currentSignals;
        }
        else
        {
            MonitoringProfiles.Add(code, new MonitoringProfileState(currentSignals));
        }

        ActiveMonitoringProfileCode = code;
    }
}

public sealed class MonitoringProfileState
{
    [BsonElement("signals")]
    public List<string> Signals { get; set; }

    [BsonElement("monitoringEntries")]
    public List<MonitoringEntry> MonitoringEntries { get; set; } = [];

    public MonitoringProfileState(List<string> signals)
    {
        Signals = signals;
    }
}

public sealed class MonitoringEntry
{
    [BsonElement("signalName")]
    public string SignalName { get; set; } = string.Empty;

    [BsonElement("value")]
    public BsonValue Value { get; set; } = BsonNull.Value;

    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; }
}
