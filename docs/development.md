# Local Development

This guide describes how to run Labnote locally, with PostgreSQL running in Docker and the backend APIs and Angular frontend running directly on the host machine.

For the complete containerized setup, see the [main README](../README.md).

## Prerequisites

- .NET 10 SDK
- Node.js 24 (recommended)
- npm
- Docker with Docker Compose v2

Unless otherwise specified, run the following commands from the repository root.

## 1. Start PostgreSQL

```bash
docker compose -f compose.dev.yaml up -d
```

The development database uses a dedicated container and persistent volume, independent of the full Docker deployment.

The development connection strings are defined in each API's `appsettings.Development.json` or application configuration.

## 2. Configure JWT Authentication

Both APIs use the same JWT signing key, stored through .NET User Secrets during local development.

Generate a signing key:

```bash
openssl rand -hex 32
```

Set the generated value:

```bash
dotnet user-secrets set "Jwt:SigningKey" "<generated-key>" \
  --project backend/src/Auth/Labnote.Auth.Api
```

Both APIs share the same development secrets store, so the key only needs to be configured once.

Never commit signing keys or other secrets to the repository.

## 3. Apply Database Migrations

Restore the local .NET tools and the solution's packages. `dotnet ef` cannot read the projects until their packages have been restored:

```bash
dotnet tool restore
dotnet restore backend/Labnote.slnx
```

Apply the Auth migrations:

```bash
dotnet ef database update \
  --project backend/src/Auth/Labnote.Auth.Infrastructure \
  --startup-project backend/src/Auth/Labnote.Auth.Api
```

Apply the Tasks migrations:

```bash
dotnet ef database update \
  --project backend/src/Tasks/Labnote.Tasks.Infrastructure \
  --startup-project backend/src/Tasks/Labnote.Tasks.Api
```

Auth migrations must be applied first because the Tasks schema contains a foreign key referencing the users table.

Each service maintains its own DbContext, migrations and migration history.

## 4. Start the Backend

Run each API in a separate terminal.

### Auth API

```bash
dotnet run --project backend/src/Auth/Labnote.Auth.Api
```

### Tasks API

```bash
dotnet run --project backend/src/Tasks/Labnote.Tasks.Api
```

### Available Endpoints

| Service | URL |
| --- | --- |
| Auth API | http://localhost:5165 |
| Auth Swagger | http://localhost:5165/swagger |
| Tasks API | http://localhost:5035 |
| Tasks Swagger | http://localhost:5035/swagger |

## 5. Optional: Seed Demo Data

Demo data is disabled by default when running the APIs locally.

To enable it, stop the APIs if they are already running and start the Auth API with:

```bash
dotnet run --project backend/src/Auth/Labnote.Auth.Api \
  -- --DemoData:Enabled=true
```

Once the Auth API is running, start the Tasks API with:

```bash
dotnet run --project backend/src/Tasks/Labnote.Tasks.Api \
  -- --DemoData:Enabled=true
```

The seed creates two demonstration users and their research tasks without duplicating existing records or overwriting existing user data.

See the [main README](../README.md) for demo credentials.

## 6. Start the Frontend

```bash
cd frontend
npm ci
npm start
```

The application is available at http://localhost:4200.

The Angular development server proxies requests to the corresponding backend APIs:

| Path | Target |
| --- | --- |
| `/api/auth` | http://localhost:5165 |
| `/api/tasks` | http://localhost:5035 |

This allows the browser to interact with both APIs through a single origin.

The local HTTP workflow relies on browser support for Secure cookies on localhost. If the browser does not support this behavior, use the HTTPS Docker setup.

## Running Tests

Run all backend unit tests:

```bash
dotnet test backend/Labnote.slnx
```

Run a specific service's tests:

```bash
dotnet test backend/Labnote.slnx --filter "FullyQualifiedName~Labnote.Auth"

dotnet test backend/Labnote.slnx --filter "FullyQualifiedName~Labnote.Tasks"
```

## Building the Application

Backend:

```bash
dotnet build backend/Labnote.slnx -c Release
```

Frontend:

```bash
cd frontend
npm run build
```

## Configuration

| Setting | Purpose |
| --- | --- |
| `Jwt` | Token signing and validation settings. |
| `ConnectionStrings` | Database connectivity. |
| `RateLimiting:Policies` | API-specific request limits. |
| `DemoData:Enabled` | Enables demonstration data. |
| `Database:MigrateOnStartup` | Enables automatic database migrations. |
| `OpenApi:Enabled` | Serves Swagger UI outside the Development environment. |
| `ReverseProxy:KnownProxies` | Trusted reverse proxy addresses. |

Configuration is managed through application settings, environment variables and .NET User Secrets.

Automatic migrations and forwarded headers are configured for the containerized deployment without affecting the default local development workflow.

## Stopping the Environment

Stop the APIs and Angular development server using `Ctrl+C`.

Stop the development database:

```bash
docker compose -f compose.dev.yaml down
```

The database volume is preserved.

To completely reset the development database:

```bash
docker compose -f compose.dev.yaml down -v
```

**Warning:** This permanently deletes all persisted development database records.
