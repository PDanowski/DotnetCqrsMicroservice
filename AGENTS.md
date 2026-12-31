# Repository contributor guidelines

These instructions apply throughout this repository. Read [`docs/CONTEXT.md`](docs/CONTEXT.md) for the repository map and contributor workflow, and [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) for current business rules, API contracts, persistence, and messaging behavior.

## Before changing code

- Inspect the relevant implementation and tests before editing; treat the source and tests as authoritative if documentation is stale.
- Keep changes focused. Preserve existing HTTP contracts, domain behavior, and established project patterns unless the task explicitly changes them.
- Do not invent business rules, event-consumer behavior, delivery guarantees, or profile data. Record unresolved design questions instead of silently choosing behavior with broad impact.

## Code and architecture

- Keep HTTP concerns in `DeviceService.Api`, domain/query/SQL persistence concerns in `DeviceService`, RabbitMQ consumption and MongoDB persistence in `MonitoringService`, and Aspire resource wiring in `AppHost`.
- Follow the existing minimal-API endpoint and command/query patterns. Prefer existing validation helpers and explicit HTTP results over duplicated validation or hidden fallbacks.
- All microservices should use lightweight CQRS: model writes and event-driven mutations as commands/handlers, and read use cases as queries. A write-only worker such as `MonitoringService` needs command handlers but does not need artificial query handlers or a separate read database.
- Respect nullable reference types and the repository's warnings-as-errors build. Avoid suppressing warnings or adding unnecessary casts.
- For EF Core changes, update the entity model, mapping, migration, and model snapshot together. Make migrations safe for existing rows and preserve profile/device foreign-key rules.
- For device or monitoring event changes, keep the contracts, publishers/consumers, tests, and architecture documentation consistent. Device writes currently commit before event publication; do not imply atomic delivery.
- Avoid unrelated refactors and dependencies. Never add credentials, secrets, or environment-specific connection details to source or docs.

## Tests and documentation

- Add or update focused tests for changed behavior. API integration tests use the test web factory, EF Core InMemory, and an in-memory event publisher; they should not require Docker.
- Update `docs/ARCHITECTURE.md` when business rules, routes, persistence, runtime topology, or events change. Update `docs/CONTEXT.md` when contributor workflow or repository structure changes.
- Keep this file concise and limited to instructions that should apply to all coding agents. Put detailed system explanations in `docs/`.
- Before handoff, run the smallest relevant test command and check the diff for accidental or unrelated changes. The standard solution checks are:

  ```bash
  dotnet build DeviceService.sln -c Release
  dotnet test DeviceService.sln -c Release
  ```
