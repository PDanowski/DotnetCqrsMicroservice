using DeviceService.Api.UseCases;
using DeviceService.Queries;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;

namespace DeviceService.Api.Tests.UseCases
{
    public class GetDevicesTests : IClassFixture<GetDevicesFixture>
    {
        private readonly GetDevicesFixture _fixture;

        public GetDevicesTests(GetDevicesFixture fixture) => _fixture = fixture;

        [Fact]
        public async Task ValidRequest_With_NoParams_ShouldReturn_200()
        {
            var response = await _fixture.Client.GetAsync("/api/Devices/");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.ReadJsonAsync<List<DeviceListItem>>();
            body.Should().NotBeNull();
            foreach (var device in _fixture.RegisteredDevices)
            {
                body!.Should().ContainEquivalentOf(device);
            }
        }

        [Fact]
        public async Task ValidRequest_With_Filter_ShouldReturn_SubsetOfRecords()
        {
            var registeredDevice = _fixture.RegisteredDevices.First();
            var response = await _fixture.Client.GetAsync($"/api/Devices/?filter={registeredDevice.Profile}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.ReadJsonAsync<List<DeviceListItem>>();
            body.Should().BeEquivalentTo(new List<DeviceListItem> { registeredDevice });
        }

        [Fact]
        public async Task ValidRequest_With_Paging_ShouldReturn_PageOfRecords()
        {
            const int page = 1;
            const int pageSize = 1;
            var expected = _fixture.RegisteredDevices.Skip(1).Take(1).ToList();
            var expectedProfile = expected.Single().Profile;

            var response = await _fixture.Client.GetAsync($"/api/Devices/?filter={expectedProfile}&page={page}&pageSize={pageSize}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.ReadJsonAsync<List<DeviceListItem>>();
            body.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task NegativePage_ShouldReturn_400()
        {
            var response = await _fixture.Client.GetAsync("/api/Devices/?page=-20");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-20)]
        public async Task NegativeOrZeroPageSize_ShouldReturn_400(int pageSize)
        {
            var response = await _fixture.Client.GetAsync($"/api/Devices/?pageSize={pageSize}");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }

    public class GetDevicesFixture : IAsyncLifetime
    {
        private readonly WarehouseTestWebApplicationFactory _factory;
        public HttpClient Client { get; }
        public List<DeviceListItem> RegisteredDevices { get; } = new();

        public GetDevicesFixture()
        {
            _factory = new WarehouseTestWebApplicationFactory();
            Client = _factory.CreateClient();
        }

        public async Task InitializeAsync()
        {
            var suffix = Guid.NewGuid().ToString("N");
            var devicesToRegister = new[]
            {
                new RegisterDeviceRequest("ABC123", "Desc1", "1.0", $"Profile1_{suffix}", $"monitor-{suffix}"),
                new RegisterDeviceRequest("DEF456", "Desc2", "2.0", $"Profile2_{suffix}", $"monitor-{suffix}"),
                new RegisterDeviceRequest("xyz001", "Desc3", "1.0.0.11", $"Profile3_{suffix}", $"monitor-{suffix}")
            };

            var profileResponse = await Client.PutAsJsonAsync(
                $"/api/monitoring-profiles/monitor-{suffix}",
                new MonitoringProfileRequest($"monitor-{suffix}", ["temperature"])
            );
            profileResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

            foreach (var registerDevice in devicesToRegister)
            {
                var response = await Client.PostAsJsonAsync("/api/Devices", registerDevice);
                response.StatusCode.Should().Be(HttpStatusCode.Created);

                var createdId = response.GetCreatedId();
                RegisteredDevices.Add(new DeviceListItem(createdId, $"{registerDevice.ProfileName}_{registerDevice.FirmwareVersion}", registerDevice.Name!));
            }
        }

        public Task DisposeAsync()
        {
            Client.Dispose();
            _factory.Dispose();
            return Task.CompletedTask;
        }
    }
}
