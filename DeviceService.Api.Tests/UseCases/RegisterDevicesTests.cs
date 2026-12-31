using DeviceService.Api.UseCases;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;

namespace DeviceService.Api.Tests.UseCases
{
    public class RegisterDeviceTests : IDisposable
    {
        private readonly WarehouseTestWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public RegisterDeviceTests()
        {
            _factory = new WarehouseTestWebApplicationFactory();
            _client = _factory.CreateClient();
        }

        [Theory]
        [MemberData(nameof(ValidRequests))]
        public async Task ValidRequest_ShouldReturn_201(RegisterDeviceRequest validRequest)
        {
            var uniqueRequest = validRequest with
            {
                ProfileName = $"{validRequest.ProfileName}_{Guid.NewGuid():N}",
                MonitoringProfileCode = await AddMonitoringProfile()
            };

            var response = await _client.PostAsJsonAsync("/api/Devices/", uniqueRequest);
            response.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public async Task InvalidRequest_ShouldReturn_400(RegisterDeviceRequest invalidRequest)
        {
            invalidRequest = invalidRequest with { MonitoringProfileCode = await AddMonitoringProfile() };
            var response = await _client.PostAsJsonAsync("/api/Devices", invalidRequest);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task RequestForExistingProfileShouldFail_ShouldReturn_409()
        {
            var sharedProfile = $"profile-{Guid.NewGuid():N}";
            var request = new RegisterDeviceRequest(
                ValidName,
                ValidDescription,
                "0.0",
                sharedProfile,
                await AddMonitoringProfile()
            );

            var created = await _client.PostAsJsonAsync("/api/Devices/", request);
            created.StatusCode.Should().Be(HttpStatusCode.Created);

            var conflict = await _client.PostAsJsonAsync("/api/Devices/", request);
            conflict.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        private const string ValidName = "Name1";
        private static string ValidVersion => "1.0.0";
        private static string ValidProfileName => "Profile1";
        private const string ValidDescription = "Description1";

        private async Task<string> AddMonitoringProfile()
        {
            var code = $"monitor-{Guid.NewGuid():N}";
            var response = await _client.PutAsJsonAsync(
                $"/api/monitoring-profiles/{code}",
                new MonitoringProfileRequest(code, ["temperature"])
            );
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
            return code;
        }

        public static TheoryData<RegisterDeviceRequest> ValidRequests = new()
        {
            new RegisterDeviceRequest(ValidName, ValidDescription, ValidVersion, ValidProfileName, "monitor"),
            new RegisterDeviceRequest(ValidName, null!, ValidVersion, ValidProfileName, "monitor")
        };

        public static TheoryData<RegisterDeviceRequest> InvalidRequests = new()
        {
            new RegisterDeviceRequest(null!, ValidDescription, ValidVersion, ValidProfileName, "monitor"),
            new RegisterDeviceRequest(ValidName, ValidDescription, null!, ValidProfileName, "monitor"),
            new RegisterDeviceRequest(ValidName, ValidDescription, ValidVersion, null!, "monitor")
        };

        public void Dispose()
        {
            _client.Dispose();
            _factory.Dispose();
        }
    }
}
