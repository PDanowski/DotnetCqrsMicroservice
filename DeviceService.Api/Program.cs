using DeviceService.Api;
using DeviceService.Api.Messaging;
using DeviceService.Api.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddRouting()
    .AddDeviceServices(builder.Configuration)
    .AddEndpointsApiExplorer()
    .AddSwaggerGen();

if (builder.Configuration.GetValue<bool>("UseInMemoryDb"))
{
    builder.Services.AddSingleton<InMemoryDeviceEventPublisher>();
    builder.Services.AddSingleton<IDeviceEventPublisher>(services =>
        services.GetRequiredService<InMemoryDeviceEventPublisher>());
}
else
{
    builder.AddRabbitMQClient("messaging");
    builder.Services.AddSingleton<IDeviceEventPublisher, RabbitMqDeviceEventPublisher>();
}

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
