# Labnote — Tasks API

The Tasks API is responsible for managing research activities throughout their lifecycle. It provides CRUD operations for research tasks, with user-specific data access and domain-level validation.

## Architecture

The service follows Clean Architecture, with independent application, domain and infrastructure layers.

| Project | Responsibility |
| --- | --- |
| `Labnote.Tasks.Api` | HTTP endpoints, middleware configuration and dependency injection. |
| `Labnote.Tasks.Application` | Task management use cases, repository interfaces, DTOs and validators. |
| `Labnote.Tasks.Domain` | Research task entity, business rules and domain constraints. |
| `Labnote.Tasks.Infrastructure` | Repository implementations, EF Core and PostgreSQL persistence. |

The service uses shared libraries for HTTP configuration, JWT validation, common exceptions and validation helpers.

Tasks has no production dependencies on the Auth service and validates access tokens independently.

## Endpoints

All endpoints require authentication.

| Method | Endpoint | Description |
| --- | --- | --- |
| GET | `/api/tasks` | Retrieves the authenticated user's tasks. |
| GET | `/api/tasks/{id}` | Retrieves a specific task. |
| POST | `/api/tasks` | Creates a research task. |
| PUT | `/api/tasks/{id}` | Updates an existing task. |
| DELETE | `/api/tasks/{id}` | Deletes an existing task. |

The OpenAPI documentation is available at:

- Docker: https://localhost:8443/swagger/tasks/
- Local development: http://localhost:5035/swagger

## Domain Model

A research task contains the following properties:

| Property | Type | Description |
| --- | --- | --- |
| Id | Guid | Unique task identifier. |
| UserId | Guid | Identifier of the task owner. |
| Title | String | Required, up to 150 characters. |
| Description | String | Optional, up to 2000 characters. |
| Status | Enum | Current task status. |
| Category | Enum | Research activity category. |
| DueDate | DateOnly | Optional deadline. |
| CreatedAt | DateTimeOffset | Creation timestamp in UTC. |
| UpdatedAt | DateTimeOffset | Optional last modification timestamp in UTC. |

### Statuses

- Pending
- InProgress
- Completed

New tasks start in the Pending status. Tasks can transition between statuses without a predefined sequence.

### Categories

- LiteratureReview
- DataCollection
- Experiment
- Analysis
- Documentation
- Other

Business rules are enforced within the domain entity to preserve its invariants independently of the API and persistence layers.

## Authentication and Authorization

The service validates the JWT received through the authentication cookie, using the shared JWT configuration.

Task ownership is determined from the authenticated user's identity, never from a client-provided user ID.

Repository queries are scoped to the authenticated user. Requests targeting nonexistent tasks or tasks belonging to another user return `404 Not Found`, preventing unauthorized access and resource existence disclosure.

State-changing requests also require the `X-Labnote-Request: 1` header for CSRF protection.

## Rate Limiting

The service uses the native ASP.NET Core rate limiting middleware with a sliding window algorithm.

| Policy | Limit | Partition |
| --- | --- | --- |
| Tasks CRUD | 120 requests/minute | User ID |

The limit is shared across all CRUD endpoints and is configurable through `appsettings.json`.

The sliding window uses six segments with no request queuing. Rejected requests return `429 Too Many Requests` with a `Retry-After` header and a ProblemDetails response.

## Persistence

The service uses its own `TasksDbContext`, repository implementation and EF Core migrations.

Although Auth and Tasks share a PostgreSQL database, each service manages its own persistence configuration and migrations.

A foreign key references the users table to preserve referential integrity. Therefore, Auth migrations must be applied before Tasks migrations.

Demo task creation is controlled through `DemoData:Enabled` and is designed to avoid duplicate records and preserve existing user data.

## Known Limitations

- Rate limiting counters are process-local and are not shared between replicas.
- Concurrent updates follow a last-write-wins approach.
- Task listings are not paginated.
- The shared database and foreign key introduce a persistence-level dependency between services.

## Running and Testing

See the [main README](../../../README.md) for Docker setup and demo credentials, and the [local development guide](../../../docs/development.md) for service-specific execution instructions.

Run the Tasks unit tests from the repository root:

```bash
dotnet test backend/Labnote.slnx --filter "FullyQualifiedName~Labnote.Tasks"
```
