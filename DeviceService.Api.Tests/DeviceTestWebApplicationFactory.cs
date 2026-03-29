using DeviceService.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace DeviceService.Api.Tests
{
    public class WarehouseTestWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"DevicesDb_{Guid.NewGuid()}";

        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll(typeof(DbContextOptions<DeviceDbContext>));
                services.AddDbContext<DeviceDbContext>(options => options.UseInMemoryDatabase(_dbName));
            });

            return base.CreateHost(builder);
        }
    }
}
