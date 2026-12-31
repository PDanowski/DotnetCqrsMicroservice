var builder = DistributedApplication.CreateBuilder(args);

var deviceDatabase = builder.AddSqlServer("sql")
    .WithDataVolume()
    .AddDatabase("DeviceDb");

builder.AddDotnetProject("device-api", "../DeviceService.Api/DeviceService.Api.csproj")
    .WithReference(deviceDatabase)
    .WaitFor(deviceDatabase)
    .WithEnvironment("UseInMemoryDb", "false");

builder.Build().Run();
