using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace DeviceService.Api.Tests
{
    public class WarehouseTestWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"DevicesDb_{Guid.NewGuid()}";

        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["UseInMemoryDb"] = "true",
                    ["InMemoryDatabaseName"] = _dbName
                });
            });

            return base.CreateHost(builder);
        }
    }
}
