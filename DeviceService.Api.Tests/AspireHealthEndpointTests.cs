using FluentAssertions;
using System.Net;

namespace DeviceService.Api.Tests;

public class AspireHealthEndpointTests
{
    [Fact]
    public async Task HealthAndLivenessEndpoints_ShouldReturnSuccess()
    {
        using var factory = new WarehouseTestWebApplicationFactory();
        using var client = factory.CreateClient();

        var healthResponse = await client.GetAsync("/health");
        var livenessResponse = await client.GetAsync("/alive");

        healthResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        livenessResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
