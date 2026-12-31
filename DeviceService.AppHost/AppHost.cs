var builder = DistributedApplication.CreateBuilder(args);

var deviceDatabase = builder.AddSqlServer("sql")
    .WithDataVolume()
    .AddDatabase("DeviceDb");

var messaging = builder.AddRabbitMQ("messaging");

var monitoringDatabase = builder.AddMongoDB("mongo")
    .WithDataVolume()
    .AddDatabase("monitoring");

builder.AddDotnetProject("device-api", "../DeviceService.Api/DeviceService.Api.csproj")
    .WithReference(deviceDatabase)
    .WithReference(messaging)
    .WaitFor(deviceDatabase)
    .WaitFor(messaging)
    .WithEnvironment("UseInMemoryDb", "false");

builder.AddDotnetProject("monitoring-service", "../MonitoringService/MonitoringService.csproj")
    .WithReference(messaging)
    .WithReference(monitoringDatabase)
    .WaitFor(messaging)
    .WaitFor(monitoringDatabase);

builder.Build().Run();
