using DeviceService.Commands;
using DeviceService.Core.Models;
using DeviceService.Persistence;
using DeviceService.Api.Messaging;
using Microsoft.EntityFrameworkCore;
using static Microsoft.AspNetCore.Http.Results;
using static DeviceService.Commands.RegisterDeviceHandler;

namespace DeviceService.Api.UseCases
{
    internal static class RegisterDeviceEndpoint
    {
        internal static IEndpointRouteBuilder UseRegisterDeviceEndpoint(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost(
                    "api/devices/",
                    async (
                        DeviceDbContext dbContext,
                        IDeviceEventPublisher deviceEvents,
                        RegisterDeviceRequest request,
                        CancellationToken cancellationToken
                    ) =>
                    {
                        var (name, description, firmwareVersion, profileName, monitoringProfileCode) = request;
                        var deviceId = Guid.NewGuid();
                        var command = RegisterDevice.From(
                            deviceId,
                            firmwareVersion,
                            profileName,
                            monitoringProfileCode,
                            name,
                            description
                        );
                        var monitoringProfile = await dbContext.FindMonitoringProfile(
                            monitoringProfileCode,
                            cancellationToken
                        );
                        if (monitoringProfile is null)
                            return NotFound();

                        await Handle(
                            dbContext.AddAndSave,
                            dbContext.DevicesWithGivenProfile,
                            monitoringProfile,
                            command,
                            cancellationToken
                        );
                        var device = await dbContext.Set<Device>()
                            .Include(item => item.MonitoringProfile)
                            .ThenInclude(profile => profile.Signals)
                            .SingleAsync(item => item.Id.Value == deviceId, cancellationToken);
                        await deviceEvents.PublishAsync(
                            DeviceChangedEvent.From("device.created", device),
                            cancellationToken
                        );
                        return Created($"/api/devices/{deviceId}", deviceId);
                    })
                .Produces(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status400BadRequest);

            return endpoints;
        }
    }

    public record RegisterDeviceRequest(
        string Name,
        string? Description,
        string FirmwareVersion,
        string ProfileName,
        string MonitoringProfileCode
    );
}
