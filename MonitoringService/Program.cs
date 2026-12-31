using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MonitoringService.Commands;
using MonitoringService.Consumers;
using MonitoringService.Persistence;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddRabbitMQClient("messaging");
builder.AddMongoDBClient("monitoring");

builder.Services.AddSingleton<IDeviceMonitoringStore, MongoDeviceMonitoringStore>();
builder.Services.AddSingleton<ProcessDeviceChangedCommandHandler>();
builder.Services.AddSingleton<ProcessMonitoringCommandHandler>();
builder.Services.AddHostedService<RabbitMqTopicConsumer>();

await builder.Build().RunAsync();
