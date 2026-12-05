# Labnote — Auth API

The Auth API is responsible for user registration, authentication, session management and JWT issuance. It uses ASP.NET Core Identity for user persistence and credential management.

## Architecture

The service follows Clean Architecture, with its own application, domain and infrastructure layers.

| Project | Responsibility |
| --- | --- |
| `Labnote.Auth.Api` | HTTP endpoints, middleware configuration and dependency injection. |
| `Labnote.Auth.Application` | Authentication use cases, interfaces, DTOs and validators. |
| `Labnote.Auth.Domain` | User model, domain constraints and password policy. |
| `Labnote.Auth.Infrastructure` | ASP.NET Core Identity, EF Core, PostgreSQL and JWT generation. |

The service also uses three shared libraries:

- `Labnote.Api.Common`: reusable HTTP middleware and API configuration.
- `Labnote.Jwt`: shared JWT configuration.
- `Labnote.SharedKernel`: common exceptions and validation helpers.

Auth has no production dependencies on the Tasks service.

## Endpoints

| Method | Endpoint | Authentication | Description |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | No | Creates a user and starts a session. |
| POST | `/api/auth/login` | No | Validates credentials and starts a session. |
| POST | `/api/auth/logout` | No | Removes the session cookie. |
| GET | `/api/auth/me` | Yes | Returns the authenticated user. |

The OpenAPI documentation is available at:

- Docker: https://localhost:8443/swagger/auth/
- Local development: http://localhost:5165/swagger

## Authentication

User credentials are managed by ASP.NET Core Identity. Passwords are hashed and never stored in plaintext.

Upon successful registration or login, the service issues an HS256 JWT with a lifetime of 60 minutes. The token is delivered through the `__Host-access-token` cookie with the following attributes:

- `HttpOnly`
- `Secure`
- `SameSite=Strict`
- `Path=/`
- No `Domain` attribute

The access token is never included in the response body.

Both APIs validate JWT signatures, issuer, audience, expiration and user identity independently, without requiring communication between services.

## Security

- Server-side registration and credential validation.
- CSRF protection through the `X-Labnote-Request: 1` header on state-changing requests.
- Idempotent logout, including expired or missing sessions.
- Cache prevention for authentication responses.
- Standardized error responses using ProblemDetails.
- Forwarded headers accepted only from explicitly trusted proxies.

## Rate Limiting

Rate limiting uses the native ASP.NET Core middleware with a sliding window algorithm, six segments per window and no request queuing.

| Endpoint | Limit | Partition |
| --- | --- | --- |
| Register | 3 requests/minute | IP address |
| Login | 5 requests/minute | IP address |
| Current user | 60 requests/minute | User ID |

Limits are configurable through `appsettings.json`.

Rejected requests return `429 Too Many Requests` with a `Retry-After` header and a ProblemDetails response.

## Persistence

The service uses its own `AuthDbContext` and EF Core migrations within the shared PostgreSQL database.

Auth migrations must be applied before Tasks migrations because research tasks reference the users table.

Demo user creation is controlled through the `DemoData:Enabled` configuration and is idempotent.

## Known Limitations

- Access tokens remain valid until expiration; server-side revocation and refresh tokens are not implemented.
- HS256 requires both APIs to share the signing key.
- Rate limiting counters are process-local and are not shared between replicas.
- Account lockout and granular role-based permissions are not implemented.

## Running and Testing

See the [main README](../../../README.md) for Docker setup and demo credentials, and the [local development guide](../../../docs/development.md) for service-specific execution instructions.

Run the Auth unit tests from the repository root:

```bash
dotnet test backend/Labnote.slnx --filter "FullyQualifiedName~Labnote.Auth"
```
