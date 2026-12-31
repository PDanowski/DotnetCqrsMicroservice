# Architecture and business rules

## System overview

DeviceService is a .NET 11 minimal-API service backed by Entity Framework Core. It stores device and monitoring-profile data in SQL Server and publishes device lifecycle events through RabbitMQ. MonitoringService is a .NET worker that consumes device lifecycle and monitoring-value messages and stores per-device monitoring state in MongoDB. .NET Aspire composes both services, SQL Server, MongoDB, and RabbitMQ for local development.

```text
HTTP clients
    |
    v
DeviceService.Api (minimal endpoints)
    |                                  RabbitMQ topic exchanges
    v                                  devices-topic / monitoring-topic
DeviceService (domain, queries, EF)           |
    |                                          v
    v                                      MonitoringService
SQL Server                                     |
                                               v
                                           MongoDB
```

All microservices follow lightweight CQRS: write use cases and event-driven state changes are modeled as commands with handlers; read use cases are modeled as queries. CQRS here is an application-code separation, not a requirement for separate read/write databases, a mediator pipeline, or independently deployed services.

`DeviceService` has both command and query use cases. `MonitoringService` is currently a write-only worker, so it handles incoming events through command handlers and has no query side. Do not add artificial queries or a read database unless a read use case is introduced.

## Projects and responsibilities

| Project | Responsibility |
| --- | --- |
| `DeviceService.Api` | HTTP endpoints, request/response contracts, dependency registration, exception handling, and device-event publishing. |
| `DeviceService` | Domain models, registration command, read queries, EF Core context, mappings, and migrations. |
| `MonitoringService` | Background consumer that dispatches device changes and monitoring values to CQRS command handlers; validates messages, updates active profiles, and persists monitoring state to MongoDB. It currently has no read queries. |
| `AppHost` | Aspire application model for all microservices and shared infrastructure: SQL Server, MongoDB, RabbitMQ, and service references. |
| `DeviceService.ServiceDefaults` | Shared Aspire service defaults, including health checks, service discovery, and telemetry. |
| `DeviceService.Api.Tests` | HTTP-level tests using an isolated EF InMemory database and an in-memory event publisher. |
| `MonitoringService.Tests` | Unit tests for profile activation, signal validation, and BSON document serialization. |

## Domain and business rules

### Devices

- A device has a server-generated GUID, a name, an optional description, a legacy `DeviceProfile`, and a required `MonitoringProfile`.
- `DeviceProfile` is the existing composite string `{ProfileName}_{FirmwareVersion}`. It is distinct from a monitoring-profile code.
- Name, profile name, firmware version, and monitoring-profile code must be nonblank. A supplied description must also be nonblank; omitting it or sending `null` is allowed.
- Registration rejects a device when another device already has the same composite `DeviceProfile`. The current check is performed in application code and maps to HTTP `409 Conflict`; it is not backed by a database unique index, so concurrent registrations are not protected by a database constraint.
- Registration requires an existing monitoring profile. A missing profile produces `404 Not Found`; invalid or blank required values produce `400 Bad Request`.
- Device `PUT` updates the name, optional description, and monitoring-profile assignment. It does not change the device's `DeviceProfile`. A missing device or monitoring profile produces `404 Not Found`.
- Device list pagination defaults to page 1 and 10 results. Page and page size must be positive.
- The device-list filter searches the composite `DeviceProfile`, name, and description. Database collation determines case sensitivity.

### Monitoring profiles and signals

- A monitoring profile is identified by its `Code` and contains a list of signal codenames.
- Multiple devices may reference the same monitoring profile; there is no profile-usage limit.
- Profile codes and signal codenames are nonblank strings of at most 200 characters. Signal codenames must be unique within one profile using ordinal string comparison. An empty signal list is allowed.
- `PUT /api/monitoring-profiles/{code}` creates or replaces a profile's complete signal list. The body must include the same code as the route. This is whole-resource replacement, not a partial update.
- The profile code is the identity: changing it means writing a different profile; there is no rename or delete endpoint.
- Devices reference profiles by code. Updating a profile's signals changes the profile data used for subsequent device reads and events; it does not itself publish device events.
- The expected deployment scale is about 1,000 devices and no more than 10 profiles. These are planning expectations, not enforced limits.

### HTTP API

All routes are under `/api`.

| Method and route | Behavior |
| --- | --- |
| `GET /api/monitoring-profiles` | Returns all profiles with `code` and `signals`. |
| `PUT /api/monitoring-profiles/{code}` | Creates/replaces one complete profile. Body: `{"code":"standard","signals":["temperature","voltage"]}`. Returns `204`, or `400` for invalid input or a route/body code mismatch. |
| `POST /api/devices` | Registers a device. Body fields: `name`, `description`, `firmwareVersion`, `profileName`, and `monitoringProfileCode`. Returns `201` with the new GUID, `404` for an unknown monitoring profile, `409` for an already-used `DeviceProfile`, or `400` for invalid values. |
| `PUT /api/devices/{id}` | Updates a device's name, description, and monitoring-profile assignment. Body fields: `name`, `description`, and `monitoringProfileCode`. Returns `204`, `404` for an unknown device/profile, or `400` for invalid input. |
| `GET /api/devices` | Returns a paged device list. Optional query parameters: `filter`, `page`, `pageSize`. List items contain `id`, `profile`, and `name`. |
| `GET /api/devices/{id}` | Returns device details including `id`, `profile`, `name`, `description`, `monitoringProfileCode`, and signal codenames. Returns `404` if the device does not exist. |

The API's exception middleware maps `ArgumentException` to `400`, `InvalidOperationException` to `409`, and otherwise-unmapped exceptions to `500`. Endpoint code returns `404` for missing device/profile records.

## Persistence

`DeviceDbContext` maps these SQL Server tables:

- `Device`: GUID primary key, owned `DeviceProfile.Value`, name, optional description, and required monitoring-profile FK.
- `MonitoringProfiles`: profile code primary key (maximum 200 characters).
- `MonitoredSignals`: one row per signal, keyed by `(MonitoringProfileCode, Codename)`; deleting a profile cascades to its signals.

The device-to-monitoring-profile FK uses `ON DELETE RESTRICT`; a profile referenced by a device cannot be deleted at the database level. Profile replacement removes obsolete signal rows and adds new ones.

The migration `20261231042000_AddMonitoringProfiles` creates these tables and seeds a `legacy` profile with no signals. Existing devices receive `MonitoringProfileCode = "legacy"` so the new required FK can be introduced without discarding existing device rows. The `legacy` profile is also returned by the profile-list endpoint until it is replaced through `PUT`.

`UseInMemoryDb=true` selects EF Core InMemory storage. Otherwise, the API uses the `ConnectionStrings:DeviceDb` SQL Server connection. The API applies migrations automatically only when running in the Development environment with the SQL Server provider. Production migration execution is not configured here and must be handled by deployment operations.

## Device-change messaging

Device registration and successful device updates publish a JSON event after saving the device to the database. The publisher declares and uses the durable RabbitMQ topic exchange `devices-topic`; routing keys are:

- `device.created`
- `device.updated`

The JSON payload uses camel-case fields:

```json
{
  "eventType": "device.updated",
  "deviceId": "00000000-0000-0000-0000-000000000000",
  "name": "sensor-1",
  "description": "Example device",
  "deviceProfile": "indoor_1.0",
  "monitoringProfileCode": "standard",
  "signals": ["temperature", "voltage"]
}
```

The exchange is a topic exchange; consumers must create and bind their own queues. The publisher does not create consumer queues. The database write happens before publishing. There is no transactional outbox, publisher-confirm workflow, retry policy, or idempotency mechanism in this code; if publishing fails, the HTTP request can fail after the database change has committed. Profile edits do not publish device events.
Device event messages are marked persistent for durable queues, but the producer does not use publisher confirms.

### MonitoringService consumption and storage

MonitoringService declares durable topic exchanges `devices-topic` and `monitoring-topic`, then declares one durable queue named `monitoring-service` and binds it to:

- `devices-topic` routing keys `device.created` and `device.updated`.
- `monitoring-topic` routing key `#` (all routing keys).

Using one queue serializes both event types through one consumer in a single process. The queue is durable; messages are manually acknowledged after processing. Invalid JSON or structurally invalid messages are logged and acknowledged (discarded). Processing/storage failures are logged and negatively acknowledged with requeue.

Device events use the producer's event body and must contain a non-empty device ID, event type (`device.created` or `device.updated`), monitoring-profile code, and a signal list (which may be empty). The consumer upserts one MongoDB document per device:

```json
{
  "_id": "00000000-0000-0000-0000-000000000000",
  "activeMonitoringProfileCode": "standard",
  "monitoringProfiles": {
    "standard": {
      "signals": ["temperature", "voltage"],
      "monitoringEntries": []
    }
  }
}
```

`DeviceId` is stored as a BSON UUID using the standard representation in MongoDB's `_id` field; the UUID string above is for readability.

`activeMonitoringProfileCode` is stored explicitly because monitoring-value messages do not carry a profile code; this also preserves the active selection across worker restarts. When a device event selects a code not present in the document, a new dictionary entry is created with the event's signal list and an empty `monitoringEntries` array. The new code becomes active. Re-selecting a code already present makes it active again and retains its accumulated entries; the signal list is refreshed from the event. A changed signal list under the same code updates that existing entry rather than creating a duplicate dictionary key.

Monitoring-value messages have this shape:

```json
{
  "deviceId": "00000000-0000-0000-0000-000000000000",
  "values": [
    {
      "signalName": "temperature",
      "value": 21.5,
      "timestamp": "2026-12-31T04:00:00Z"
    }
  ]
}
```

Each value is matched by `signalName` against the active profile's signals using ordinal comparison. Supported values are appended as monitoring-entry objects containing `signalName`, `value`, and `timestamp`; JSON values are stored as BSON values and timestamps are normalized to UTC. Unsupported or malformed individual values are skipped with a warning while valid values in the same message are retained. Messages for unknown devices or devices without an active profile are logged and ignored.

The worker stores data in MongoDB database `monitoring`, collection `deviceMonitorings`, keyed by `DeviceId`. It uses a durable queue and manual acknowledgements, but messages do not have an application-level deduplication ID. Redelivery after a successful write but before acknowledgement can therefore append the same monitoring values more than once. The single shared queue serializes work within one worker instance; concurrent worker replicas may require additional concurrency control.

When `UseInMemoryDb=true`, the API registers `InMemoryDeviceEventPublisher` instead of connecting to RabbitMQ. This is used by HTTP tests and by the API's standalone in-memory configuration.

## Aspire and runtime configuration

- `AppHost` creates SQL Server resource `sql`, database `DeviceDb`, RabbitMQ resource `messaging`, MongoDB resource `mongo`, and database `monitoring`.
- The API receives SQL Server and RabbitMQ references and is configured with `UseInMemoryDb=false`. MonitoringService receives RabbitMQ and MongoDB references.
- SQL Server data uses an Aspire data volume. Aspire supplies resource connection details to the API.
- MongoDB data uses an Aspire data volume.
- `DeviceService.Api/appsettings.json` defaults to InMemory storage for standalone local runs. Running the AppHost overrides that setting to SQL Server.
- The Aspire service defaults expose health endpoints, service discovery, and OpenTelemetry integration.

## Tests and automation

The test web application factory sets `UseInMemoryDb=true` and generates a unique database name per factory. API and processor unit tests do not require Docker, MongoDB, or an active RabbitMQ broker.

Run the same checks used by CI:

```bash
dotnet restore DeviceService.sln
dotnet build DeviceService.sln -c Release --no-restore
dotnet test DeviceService.sln -c Release
```

The GitHub Actions workflow targets .NET 11 and runs restore, Release build, and tests. It does not start Aspire or containers.

## Deliberate boundaries and open concerns

- There is no authentication or authorization policy in the current API.
- There are no profile delete, device delete, or separate profile rename operations.
- The device-profile uniqueness check is not concurrency-safe without a database unique constraint.
- Event publication is not atomic with persistence and has no publisher confirms; consider an outbox and retry/confirm behavior if delivery guarantees become a requirement.
- Consumer retention policy, dead-letter topology, and schema-versioning are not defined by this service.
- Monitoring values have no application-level deduplication ID. Consumer redelivery can append duplicates.
- The shared queue serializes processing within one worker instance, but concurrent replicas can race while replacing MongoDB documents.
- SQL Server migration execution outside Development is an operational responsibility not implemented by this repository.
