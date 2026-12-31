# Minimal API microservice with .NET 11 and CQRS

Architecture, business rules, and AI contributor context are documented in [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) and [`docs/CONTEXT.md`](docs/CONTEXT.md).

## AI contributor setup

AI coding instructions are in [`AGENTS.md`](AGENTS.md). Read it before making changes; it links to the repository context and architecture guides.

- .NET 11
- Entity Framework Core
- xUnit
- Docker
- .NET Aspire (SQL Server, MongoDB, and RabbitMQ)

## Prerequisites

- .NET SDK 11.x
- Docker Desktop or another running Docker daemon (for Aspire SQL Server, MongoDB, and RabbitMQ resources)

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

Aspire starts the Device API, MonitoringService worker, SQL Server, MongoDB, and RabbitMQ, then supplies their connection details. Monitoring profiles can be replaced with `PUT /api/monitoring-profiles/{code}` using a JSON body such as `{"code":"standard","signals":["temperature","voltage"]}` and listed with `GET /api/monitoring-profiles`. Device registration and updates publish events to `devices-topic`; MonitoringService also consumes measurement events from `monitoring-topic` and stores per-device history in MongoDB.

```bash
dotnet run --project AppHost
```

Open the Aspire dashboard URL printed in the console to view both services, SQL Server, MongoDB, RabbitMQ, logs, traces, and health checks. Database data is stored in Docker volumes.

The API tests use an isolated in-memory database, and MonitoringService tests use a fake store; tests do not require Docker.

## CI

GitHub Actions uses .NET 11 to restore and build the full solution, including the Aspire AppHost, then runs the test suite:

`.github/workflows/ci.yml`

CI does not start the Aspire AppHost or require Docker. API tests use an isolated in-memory database, and MonitoringService tests do not require external services.
