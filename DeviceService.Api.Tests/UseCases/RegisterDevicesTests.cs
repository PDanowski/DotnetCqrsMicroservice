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
                ProfileName = $"{validRequest.ProfileName}_{Guid.NewGuid():N}"
            };

            var response = await _client.PostAsJsonAsync("/api/Devices/", uniqueRequest);
            response.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public async Task InvalidRequest_ShouldReturn_400(RegisterDeviceRequest invalidRequest)
        {
            var response = await _client.PostAsJsonAsync("/api/Devices", invalidRequest);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task RequestForExistingProfileShouldFail_ShouldReturn_409()
        {
            var sharedProfile = $"profile-{Guid.NewGuid():N}";
            var request = new RegisterDeviceRequest(ValidName, ValidDescription, "0.0", sharedProfile);

            var created = await _client.PostAsJsonAsync("/api/Devices/", request);
            created.StatusCode.Should().Be(HttpStatusCode.Created);

            var conflict = await _client.PostAsJsonAsync("/api/Devices/", request);
            conflict.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        private const string ValidName = "Name1";
        private static string ValidVersion => "1.0.0";
        private static string ValidProfileName => "Profile1";
        private const string ValidDescription = "Description1";

        public static TheoryData<RegisterDeviceRequest> ValidRequests = new()
        {
            new RegisterDeviceRequest(ValidName, ValidDescription, ValidVersion, ValidProfileName),
            new RegisterDeviceRequest(ValidName, null!, ValidVersion, ValidProfileName)
        };

        public static TheoryData<RegisterDeviceRequest> InvalidRequests = new()
        {
            new RegisterDeviceRequest(null!, ValidDescription, ValidVersion, ValidProfileName),
            new RegisterDeviceRequest(ValidName, ValidDescription, null!, ValidProfileName),
            new RegisterDeviceRequest(ValidName, ValidDescription, ValidVersion, null!)
        };

        public void Dispose()
        {
            _client.Dispose();
            _factory.Dispose();
        }
    }
}
