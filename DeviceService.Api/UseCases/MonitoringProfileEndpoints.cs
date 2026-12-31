using DeviceService.Core.Models;
using DeviceService.Persistence;
using Microsoft.EntityFrameworkCore;
using static Microsoft.AspNetCore.Http.Results;

namespace DeviceService.Api.UseCases;

internal static class MonitoringProfileEndpoints
{
    internal static IEndpointRouteBuilder UseMonitoringProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                "/api/monitoring-profiles",
                async (DeviceDbContext dbContext, CancellationToken cancellationToken) =>
                {
                    var profiles = await dbContext.MonitoringProfiles
                        .AsNoTracking()
                        .Include(profile => profile.Signals)
                        .Select(profile => new MonitoringProfileResponse(
                            profile.Code,
                            profile.Signals.Select(signal => signal.Codename).ToArray()
                        ))
                        .ToListAsync(cancellationToken);
                    return Ok(profiles);
                })
            .Produces<IReadOnlyList<MonitoringProfileResponse>>();

        endpoints.MapPut(
                "/api/monitoring-profiles/{code}",
                async (
                    string code,
                    MonitoringProfileRequest request,
                    DeviceDbContext dbContext,
                    CancellationToken cancellationToken) =>
                {
                    if (string.IsNullOrWhiteSpace(code) ||
                        code.Length > 200 ||
                        !string.Equals(code, request.Code, StringComparison.Ordinal) ||
                        request.Signals is null ||
                        request.Signals.Any(signal => string.IsNullOrWhiteSpace(signal) || signal.Length > 200) ||
                        request.Signals.Distinct(StringComparer.Ordinal).Count() != request.Signals.Length)
                        return BadRequest();

                    var profile = await dbContext.MonitoringProfiles
                        .Include(item => item.Signals)
                        .SingleOrDefaultAsync(item => item.Code == code, cancellationToken);

                    if (profile is null)
                    {
                        profile = new MonitoringProfile(code, request.Signals);
                        dbContext.MonitoringProfiles.Add(profile);
                    }
                    else
                    {
                        var removedSignals = profile.Signals
                            .Where(signal => !request.Signals.Contains(signal.Codename, StringComparer.Ordinal))
                            .ToArray();
                        foreach (var signal in removedSignals)
                            profile.Signals.Remove(signal);

                        var existingCodenames = profile.Signals
                            .Select(signal => signal.Codename)
                            .ToHashSet(StringComparer.Ordinal);
                        foreach (var codename in request.Signals.Where(name => !existingCodenames.Contains(name)))
                            profile.Signals.Add(new MonitoredSignal(code, codename));
                    }

                    await dbContext.SaveChangesAsync(cancellationToken);
                    return NoContent();
                })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest);

        return endpoints;
    }
}

public sealed record MonitoringProfileRequest(string Code, string[] Signals);

public sealed record MonitoringProfileResponse(string Code, IReadOnlyList<string> Signals);
