# Minimal API microservice with .NET 10 and CQRS

- .NET 10
- Entity Framework Core
- xUnit
- Docker

## Prerequisites

- .NET SDK 10.x

## Build and test

```bash
dotnet restore DeviceService.sln
dotnet build DeviceService.sln -c Release --no-restore
dotnet test DeviceService.sln -c Release
```

## Run API

```bash
dotnet run --project DeviceService.Api
```

## CI

GitHub Actions workflow is available at:

`.github/workflows/ci.yml`
