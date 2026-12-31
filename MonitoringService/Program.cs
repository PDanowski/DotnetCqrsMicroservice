using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MonitoringService.Consumers;
using MonitoringService.Persistence;
using MonitoringService.Processing;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddRabbitMQClient("messaging");
builder.AddMongoDBClient("monitoring");

builder.Services.AddSingleton<IDeviceMonitoringStore, MongoDeviceMonitoringStore>();
builder.Services.AddSingleton<DeviceMonitoringProcessor>();
builder.Services.AddHostedService<RabbitMqTopicConsumer>();

await builder.Build().RunAsync();
