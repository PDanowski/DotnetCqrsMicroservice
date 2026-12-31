# Repository context for AI contributors

This document is a working context file for coding agents and other contributors. It records repository facts and constraints; it does not replace source code, tests, or explicit user requirements. If this document disagrees with the implementation, verify the source and update this document when the implementation intentionally changes.

The root [`AGENTS.md`](../AGENTS.md) contains the concise instructions intended to apply automatically to coding agents across this repository.

## What this service does

DeviceService is a .NET 11 minimal API for registering, listing, and reading devices. Devices retain a legacy composite `DeviceProfile` (`{profileName}_{firmwareVersion}`) and reference a database-backed `MonitoringProfile` by `MonitoringProfileCode`. Profiles are maintained as whole JSON structures through HTTP `PUT` and listed through `GET`. Device creation and updates publish profile-aware events to RabbitMQ. The separate `MonitoringService` worker consumes those events and measurement messages, then maintains device monitoring documents in MongoDB.

The expected product scale is approximately 1,000 devices and at most 10 monitoring profiles. Do not add caching or scale machinery on the assumption that current traffic requires it.

## Domain facts to preserve

1. `DeviceProfile` and `MonitoringProfileCode` are separate concepts. `DeviceProfile` is built from profile name and firmware version; the monitoring-profile code is the FK to the monitoring profile and its signal codenames.
2. One device per composite `DeviceProfile` is currently enforced during registration. The check is application-level, not a unique database index.
3. Device registration requires an already stored monitoring profile. Device `PUT` may change its name, description, and monitoring-profile code, but does not change its existing `DeviceProfile`.
4. Multiple devices may share a monitoring profile. Registration values for name, profile name, firmware version, and monitoring-profile code are nonblank; description is optional but cannot be blank when supplied.
5. Monitoring-profile `PUT` replaces the complete signal list. The route code must match the body code; signal names cannot be blank, longer than 200 characters, or duplicated under ordinal comparison. Empty lists are valid.
6. Device creation/update events include the assigned profile code and current signal list. A profile edit by itself does not emit events for every device referencing it.
7. MonitoringService persists the active profile code separately because monitoring messages identify the device and signal values but do not include a profile code.
8. When a profile code not yet present in a device document is selected, create a profile dictionary entry with the signal snapshot and an empty monitoring-entry list. Re-activating a previously used code retains that entry and its history.
9. Monitoring messages are validated against the active profile. Skip unsupported individual values with a warning and persist supported values from the same message.
10. The database save precedes device-event publication. Messages are persistent, but there is no outbox or publisher confirms; consumer redelivery can duplicate stored monitoring entries because messages have no deduplication ID.
11. The migration creates a `legacy` profile and assigns it to existing devices so the required profile FK can be introduced without losing rows.

See [ARCHITECTURE.md](ARCHITECTURE.md) for HTTP contracts, persistence schema, event format, runtime setup, and operational boundaries.

## Code map

- `DeviceService.Api/Program.cs`: ASP.NET composition, service defaults, OpenAPI, and middleware pipeline.
- `DeviceService.Api/Configuration.cs`: database provider selection, migration startup policy, and endpoint registration.
- `DeviceService.Api/UseCases/`: minimal API route handlers and HTTP contracts.
- `DeviceService.Api/Messaging/`: event contract and RabbitMQ/in-memory publishers.
- `DeviceService.Api/Middlewares/` and `Mappers/`: exception-to-HTTP behavior.
- `DeviceService/Core/Models/`: `Device`, `DeviceProfile`, `MonitoringProfile`, monitored signals, and typed device ID.
- `DeviceService/Commands/`: registration command/handler.
- `DeviceService/Queries/`: list and detail query behavior.
- `DeviceService/Persistence/`: EF context, entity mappings, context extensions, and migrations.
- `AppHost/`: Aspire resources and wiring for all microservices.
- `DeviceService.ServiceDefaults/`: shared Aspire telemetry, health, and service-discovery setup.
- `DeviceService.Api.Tests/`: HTTP integration tests using a unique in-memory database and in-memory event publisher.
- `MonitoringService/`: RabbitMQ consumer, transport contracts, CQRS command handlers for device changes and monitoring values, per-device monitoring model, and MongoDB repository.
- `MonitoringService.Tests/`: command-handler behavior and BSON document serialization tests using a fake store.

## Contributor workflow

- Make surgical changes and preserve existing route, JSON, persistence, and event behavior unless a requirement explicitly changes it.
- Read the relevant implementation and tests before editing. Prefer current endpoint/query/persistence patterns over introducing a new framework or abstraction.
- Add or update focused tests for changed behavior, especially HTTP status codes, whole-profile replacement, profile activation, supported/unsupported signal handling, and event payloads.
- When changing entity relationships or database fields, update the EF mapping, migration, and model snapshot together. Keep migration behavior for existing rows explicit.
- When changing an API contract or business rule, update `ARCHITECTURE.md` and this file in the same change. Keep `README.md` focused on quick start/build information and link to these documents.
- When changing device or monitoring message shape, routing keys, or delivery behavior, update the contracts, publisher/consumer, tests, and architecture documentation together.
- Do not invent profile catalog data, event-consumer behavior, delivery guarantees, or security policy that is not specified by the user or implemented in the repository. Record unresolved operational questions as open concerns rather than presenting assumptions as rules.
- Do not store credentials or secrets in source or documentation.

## Build, test, and run

Prerequisite: .NET SDK 11.x. Docker is needed only when running the Aspire AppHost.

```bash
dotnet restore DeviceService.sln
dotnet build DeviceService.sln -c Release --no-restore
dotnet test DeviceService.sln -c Release
```

Run the API on its standalone InMemory configuration:

```bash
dotnet run --project DeviceService.Api
```

Run the integrated SQL Server/RabbitMQ environment:

```bash
dotnet run --project AppHost
```

The API tests use EF Core InMemory and an in-memory event publisher; MonitoringService tests use a fake persistence store. Tests should not need Docker or external services. The AppHost uses SQL Server, MongoDB, and RabbitMQ.

## Known implementation boundaries

- Device-profile uniqueness is subject to races because it is not a database unique index.
- Message publication can fail after the database transaction has committed; no outbox, retries, publisher confirms, or idempotency tokens are currently implemented.
- MonitoringService uses one durable queue for both exchanges and one consumer per worker process. Horizontal replicas can process device and measurement events concurrently; Mongo writes are read/replace upserts and are not protected against cross-replica lost updates.
- EF migrations are applied automatically only in Development with SQL Server. The repository does not configure production migration rollout.
- No authentication, authorization, profile deletion, device deletion, or monitoring-profile catalog seeding beyond the migration's `legacy` compatibility profile is defined. The producer/schema for `monitoring-topic` is outside this repository.
