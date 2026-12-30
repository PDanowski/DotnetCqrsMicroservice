# Minimal API microservice with .NET 11 and CQRS

- .NET 11
- Entity Framework Core
- xUnit
- Docker
- .NET Aspire

## Prerequisites

- .NET SDK 11.x
- Docker Desktop or another running Docker daemon (for the Aspire SQL Server resource)

## Build and test

```bash
dotnet restore DeviceService.sln
dotnet build DeviceService.sln -c Release --no-restore
dotnet test DeviceService.sln -c Release
```

## Run API

Run the API with the in-memory database:

```bash
dotnet run --project DeviceService.Api
```

## Run with .NET Aspire

Aspire starts the API and a SQL Server container, then supplies the database connection string to the API.

```bash
dotnet run --project DeviceService.AppHost
```

Open the Aspire dashboard URL printed in the console to view the API, SQL Server, logs, traces, and health checks. The SQL Server data is stored in a Docker volume.

The test project continues to use an isolated in-memory database and does not require Docker.

## CI

GitHub Actions uses .NET 11 to restore and build the full solution, including the Aspire AppHost, then runs the test suite:

`.github/workflows/ci.yml`

CI does not start the Aspire AppHost or require Docker. The API tests use an isolated in-memory database; the SQL Server container is for local Aspire runs.
