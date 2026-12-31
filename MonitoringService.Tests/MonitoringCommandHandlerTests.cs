using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MonitoringService.Commands;
using MonitoringService.Contracts;
using MonitoringService.Models;
using MonitoringService.Persistence;
using Xunit;

namespace MonitoringService.Tests;

public sealed class MonitoringCommandHandlerTests
{
    private readonly FakeDeviceMonitoringStore _store = new();
    private readonly ProcessDeviceChangedCommandHandler _deviceChangedHandler;
    private readonly ProcessMonitoringCommandHandler _monitoringHandler;

    public MonitoringCommandHandlerTests()
    {
        _deviceChangedHandler = new ProcessDeviceChangedCommandHandler(_store);
        _monitoringHandler = new ProcessMonitoringCommandHandler(
            _store,
            NullLogger<ProcessMonitoringCommandHandler>.Instance
        );
    }

    private Task ProcessDeviceChangedAsync(DeviceChangedMessage message, CancellationToken cancellationToken) =>
        _deviceChangedHandler.HandleAsync(new ProcessDeviceChangedCommand(message), cancellationToken);

    private Task ProcessMonitoringAsync(MonitoringMessage message, CancellationToken cancellationToken) =>
        _monitoringHandler.HandleAsync(new ProcessMonitoringCommand(message), cancellationToken);

    [Fact]
    public async Task ProfileChangeCreatesActiveProfileAndUnsupportedSignalsAreSkipped()
    {
        var deviceId = Guid.NewGuid();
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.created", deviceId, "profile-a", ["temperature"]),
            CancellationToken.None
        );
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.updated", deviceId, "profile-b", ["voltage"]),
            CancellationToken.None
        );

        var timestamp = DateTimeOffset.Parse("2026-12-31T04:00:00-05:00");
        await ProcessMonitoringAsync(
            new MonitoringMessage(
                deviceId,
                [
                    new MonitoringValue("voltage", JsonValue("12.5"), timestamp),
                    new MonitoringValue("temperature", JsonValue("22"), timestamp)
                ]
            ),
            CancellationToken.None
        );

        var document = _store.Documents[deviceId];
        document.ActiveMonitoringProfileCode.Should().Be("profile-b");
        document.MonitoringProfiles.Should().HaveCount(2);
        document.MonitoringProfiles["profile-a"].MonitoringEntries.Should().BeEmpty();

        var entries = document.MonitoringProfiles["profile-b"].MonitoringEntries;
        entries.Should().ContainSingle();
        entries[0].SignalName.Should().Be("voltage");
        entries[0].Value.Should().Be(new BsonDecimal128(Decimal128.Parse("12.5")));
        entries[0].Timestamp.Should().Be(timestamp.UtcDateTime);
    }

    [Fact]
    public async Task MonitoringMessageForUnknownDeviceIsIgnored()
    {
        await ProcessMonitoringAsync(
            new MonitoringMessage(Guid.NewGuid(), [new MonitoringValue("temperature", JsonValue("20"), DateTimeOffset.UtcNow)]),
            CancellationToken.None
        );

        _store.Documents.Should().BeEmpty();
    }

    [Fact]
    public async Task ReactivatingProfileRetainsEntriesAndRefreshesItsSignalSnapshot()
    {
        var deviceId = Guid.NewGuid();
        var timestamp = DateTimeOffset.Parse("2026-12-31T04:00:00Z");
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.created", deviceId, "profile-a", ["temperature"]),
            CancellationToken.None
        );
        await ProcessMonitoringAsync(
            new MonitoringMessage(
                deviceId,
                [new MonitoringValue("temperature", JsonValue("21"), timestamp)]
            ),
            CancellationToken.None
        );
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.updated", deviceId, "profile-b", ["voltage"]),
            CancellationToken.None
        );
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.updated", deviceId, "profile-a", ["temperature", "humidity"]),
            CancellationToken.None
        );

        var document = _store.Documents[deviceId];
        document.ActiveMonitoringProfileCode.Should().Be("profile-a");
        document.MonitoringProfiles.Should().HaveCount(2);
        document.MonitoringProfiles["profile-a"].Signals.Should().BeEquivalentTo(["temperature", "humidity"]);
        document.MonitoringProfiles["profile-a"].MonitoringEntries.Should().ContainSingle();
        document.MonitoringProfiles["profile-b"].MonitoringEntries.Should().BeEmpty();
    }

    [Fact]
    public async Task InvalidAndUnsupportedValuesAreSkippedWhileValidValuesArePersisted()
    {
        var deviceId = Guid.NewGuid();
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.created", deviceId, "profile-a", ["temperature"]),
            CancellationToken.None
        );

        await ProcessMonitoringAsync(
            new MonitoringMessage(
                deviceId,
                [
                    new MonitoringValue("humidity", JsonValue("50"), DateTimeOffset.UtcNow),
                    new MonitoringValue("temperature", default, DateTimeOffset.UtcNow),
                    new MonitoringValue("temperature", JsonValue("null"), DateTimeOffset.UtcNow),
                    new MonitoringValue("", JsonValue("20"), DateTimeOffset.UtcNow),
                    new MonitoringValue("temperature", JsonValue("30"), default)
                ]
            ),
            CancellationToken.None
        );

        var entries = _store.Documents[deviceId].MonitoringProfiles["profile-a"].MonitoringEntries;
        entries.Should().ContainSingle();
        entries[0].Value.Should().Be(BsonNull.Value);
    }

    [Fact]
    public async Task InvalidDeviceChangeMessageIsRejectedWithoutSaving()
    {
        var act = () => ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.deleted", Guid.NewGuid(), "profile-a", ["temperature"]),
            CancellationToken.None
        );

        await act.Should().ThrowAsync<InvalidDataException>();
        _store.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task MongoDocumentRoundTripsActiveProfileAndSignalEntries()
    {
        var deviceId = Guid.NewGuid();
        await ProcessDeviceChangedAsync(
            new DeviceChangedMessage("device.created", deviceId, "profile-a", ["temperature"]),
            CancellationToken.None
        );
        await ProcessMonitoringAsync(
            new MonitoringMessage(
                deviceId,
                [new MonitoringValue(
                    "temperature",
                    JsonValue("{\"value\":21.5,\"unit\":\"c\"}"),
                    DateTimeOffset.Parse("2026-12-31T04:00:00Z"))]
            ),
            CancellationToken.None
        );

        var serialized = _store.Documents[deviceId].ToBsonDocument();
        var restored = BsonSerializer.Deserialize<DeviceMonitoring>(serialized);

        restored.DeviceId.Should().Be(deviceId);
        restored.ActiveMonitoringProfileCode.Should().Be("profile-a");
        restored.MonitoringProfiles["profile-a"].Signals.Should().ContainSingle("temperature");
        var entry = restored.MonitoringProfiles["profile-a"].MonitoringEntries.Should().ContainSingle().Subject;
        entry.SignalName.Should().Be("temperature");
        entry.Value["value"].Should().Be(new BsonDecimal128(Decimal128.Parse("21.5")));
        entry.Value["unit"].Should().Be("c");
    }

    private static JsonElement JsonValue(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class FakeDeviceMonitoringStore : IDeviceMonitoringStore
    {
        public Dictionary<Guid, DeviceMonitoring> Documents { get; } = [];

        public int SaveCount { get; private set; }

        public Task<DeviceMonitoring?> FindAsync(Guid deviceId, CancellationToken cancellationToken)
        {
            Documents.TryGetValue(deviceId, out var document);
            return Task.FromResult(document);
        }

        public Task SaveAsync(DeviceMonitoring document, CancellationToken cancellationToken)
        {
            SaveCount++;
            Documents[document.DeviceId] = document;
            return Task.CompletedTask;
        }
    }
}
