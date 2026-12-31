using DeviceService.Api.UseCases;
using DeviceService.Queries;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;

namespace DeviceService.Api.Tests.UseCases
{
    public class GetDeviceDetailsTests : IClassFixture<GetDeviceDetailsFixture>
    {
        private readonly GetDeviceDetailsFixture _fixture;

        public GetDeviceDetailsTests(GetDeviceDetailsFixture fixture) => _fixture = fixture;

        [Fact]
        public async Task ValidRequest_With_NoParams_ShouldReturn_200()
        {
            var response = await _fixture.Client.GetAsync($"/api/Devices/{_fixture.ExistingDevice.Id}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.ReadJsonAsync<DeviceDetails>();
            body.Should().BeEquivalentTo(_fixture.ExistingDevice);
        }

        [Theory]
        [InlineData(12)]
        [InlineData("not-a-guid")]
        public async Task InvalidGuidId_ShouldReturn_404(object invalidId)
        {
            var response = await _fixture.Client.GetAsync($"/api/Devices/{invalidId}");
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task NotExistingId_ShouldReturn_404()
        {
            var response = await _fixture.Client.GetAsync($"/api/Devices/{Guid.NewGuid()}");
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }

    public class GetDeviceDetailsFixture : IAsyncLifetime
    {
        private readonly WarehouseTestWebApplicationFactory _factory;
        public HttpClient Client { get; }
        public DeviceDetails ExistingDevice { get; private set; } = default!;

        public GetDeviceDetailsFixture()
        {
            _factory = new WarehouseTestWebApplicationFactory();
            Client = _factory.CreateClient();
        }

        public async Task InitializeAsync()
        {
            var monitoringProfileCode = $"monitor-{Guid.NewGuid():N}";
            var profileResponse = await Client.PutAsJsonAsync(
                $"/api/monitoring-profiles/{monitoringProfileCode}",
                new MonitoringProfileRequest(monitoringProfileCode, ["temperature"])
            );
            profileResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
            var request = new RegisterDeviceRequest(
                "ABC123",
                "Description",
                "1.0.0",
                $"ProfileName_{Guid.NewGuid():N}",
                monitoringProfileCode
            );
            var response = await Client.PostAsJsonAsync("/api/Devices", request);

            response.StatusCode.Should().Be(HttpStatusCode.Created);
            var id = response.GetCreatedId();

            ExistingDevice = new DeviceDetails(
                id,
                $"{request.ProfileName}_{request.FirmwareVersion}",
                request.Name!,
                request.Description,
                monitoringProfileCode,
                ["temperature"]
            );
        }

        public Task DisposeAsync()
        {
            Client.Dispose();
            _factory.Dispose();
            return Task.CompletedTask;
        }
    }
}
