using DeviceService.Api.Messaging;
using DeviceService.Api.UseCases;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace DeviceService.Api.Tests.UseCases;

public sealed class MonitoringProfileAndDeviceUpdateTests : IDisposable
{
    private readonly WarehouseTestWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public MonitoringProfileAndDeviceUpdateTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task ProfileCanBeReplacedAndDeviceChangesPublishEventsWithSignals()
    {
        const string initialCode = "standard";
        const string updatedCode = "extended";
        await PutProfile(initialCode, ["temperature"]);
        await PutProfile(initialCode, ["temperature", "humidity"]);
        await PutProfile(updatedCode, ["voltage"]);

        var profiles = await _client.GetFromJsonAsync<MonitoringProfileResponse[]>("/api/monitoring-profiles");
        profiles.Should().ContainEquivalentOf(
            new MonitoringProfileResponse(initialCode, ["temperature", "humidity"])
        );

        var registration = new RegisterDeviceRequest(
            "sensor-1",
            "initial",
            "1.0",
            $"device-profile-{Guid.NewGuid():N}",
            initialCode
        );
        var created = await _client.PostAsJsonAsync("/api/devices", registration);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var deviceId = created.GetCreatedId();

        var publisher = _factory.Services.GetRequiredService<InMemoryDeviceEventPublisher>();
        publisher.Events.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new DeviceChangedEvent(
                "device.created",
                deviceId,
                registration.Name,
                registration.Description,
                $"{registration.ProfileName}_{registration.FirmwareVersion}",
                initialCode,
                ["temperature", "humidity"]
            )
        );

        var update = await _client.PutAsJsonAsync(
            $"/api/devices/{deviceId}",
            new UpdateDeviceRequest("sensor-renamed", "updated", updatedCode)
        );
        update.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var device = await _client.GetFromJsonAsync<DeviceDetailsResponse>($"/api/devices/{deviceId}");
        device.Should().BeEquivalentTo(
            new DeviceDetailsResponse(deviceId, "sensor-renamed", "updated", updatedCode, ["voltage"])
        );
        publisher.Events.Should().HaveCount(2);
        publisher.Events[1].Should().BeEquivalentTo(
            new DeviceChangedEvent(
                "device.updated",
                deviceId,
                "sensor-renamed",
                "updated",
                $"{registration.ProfileName}_{registration.FirmwareVersion}",
                updatedCode,
                ["voltage"]
            )
        );
    }

    [Fact]
    public async Task RegisteringDeviceWithUnknownMonitoringProfileReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/devices",
            new RegisterDeviceRequest(
                "sensor-1",
                null,
                "1.0",
                $"device-profile-{Guid.NewGuid():N}",
                "unknown-profile"
            )
        );

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task PutProfile(string code, string[] signals)
    {
        var response = await _client.PutAsJsonAsync(
            $"/api/monitoring-profiles/{code}",
            new MonitoringProfileRequest(code, signals)
        );
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private sealed record DeviceDetailsResponse(
        Guid Id,
        string Name,
        string? Description,
        string MonitoringProfileCode,
        IReadOnlyList<string> Signals
    );
}
