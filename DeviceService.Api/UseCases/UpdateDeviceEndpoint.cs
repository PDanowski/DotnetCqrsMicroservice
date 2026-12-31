using DeviceService.Api.Messaging;
using DeviceService.Core.Models;
using DeviceService.Persistence;
using Microsoft.EntityFrameworkCore;
using static Microsoft.AspNetCore.Http.Results;

namespace DeviceService.Api.UseCases;

internal static class UpdateDeviceEndpoint
{
    internal static IEndpointRouteBuilder UseUpdateDeviceEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut(
                "/api/devices/{id:guid}",
                async (
                    Guid id,
                    UpdateDeviceRequest request,
                    DeviceDbContext dbContext,
                    IDeviceEventPublisher deviceEvents,
                    CancellationToken cancellationToken) =>
                {
                    if (string.IsNullOrWhiteSpace(request.Name) ||
                        string.IsNullOrWhiteSpace(request.MonitoringProfileCode))
                        return BadRequest();

                    var device = await dbContext.Set<Device>()
                        .Include(item => item.MonitoringProfile)
                        .ThenInclude(profile => profile.Signals)
                        .SingleOrDefaultAsync(item => item.Id.Value == id, cancellationToken);
                    if (device is null)
                        return NotFound();

                    var monitoringProfile = await dbContext.FindMonitoringProfile(
                        request.MonitoringProfileCode,
                        cancellationToken
                    );
                    if (monitoringProfile is null)
                        return NotFound();

                    device.Name = request.Name;
                    device.Description = request.Description;
                    device.MonitoringProfile = monitoringProfile;
                    device.MonitoringProfileCode = monitoringProfile.Code;

                    await dbContext.SaveChangesAsync(cancellationToken);
                    await deviceEvents.PublishAsync(
                        DeviceChangedEvent.From("device.updated", device),
                        cancellationToken
                    );
                    return NoContent();
                })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }
}

public sealed record UpdateDeviceRequest(string Name, string? Description, string MonitoringProfileCode);
