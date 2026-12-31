using System.Diagnostics.CodeAnalysis;

namespace DeviceService.Core.Models;

public class MonitoringProfile
{
    public required string Code { get; init; }

    public ICollection<MonitoredSignal> Signals { get; init; } = new List<MonitoredSignal>();

    private MonitoringProfile() { }

    [SetsRequiredMembers]
    public MonitoringProfile(string code, IEnumerable<string> signals)
    {
        Code = code;
        Signals = signals
            .Select(codename => new MonitoredSignal(code, codename))
            .ToList();
    }
}

public class MonitoredSignal
{
    public required string MonitoringProfileCode { get; init; }

    public required string Codename { get; init; }

    private MonitoredSignal() { }

    [SetsRequiredMembers]
    public MonitoredSignal(string monitoringProfileCode, string codename)
    {
        MonitoringProfileCode = monitoringProfileCode;
        Codename = codename;
    }
}
