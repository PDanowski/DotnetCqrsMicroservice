using DeviceService.Api;
using DeviceService.Api.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddRouting()
    .AddDeviceServices(builder.Configuration)
    .AddEndpointsApiExplorer()
    .AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandlingMiddleware()
    .UseRouting()
    .UseEndpoints(endpoints =>
    {
        endpoints.UseDevicesServiceEndpoints();
    })
    .ConfigureDevicesService(app.Configuration)
    .UseSwagger()
    .UseSwaggerUI();

app.MapDefaultEndpoints();

app.Run();

namespace DeviceService.Api
{
    public partial class Program
    {
    }
}
