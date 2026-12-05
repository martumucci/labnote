# Labnote

Labnote is a research task manager designed to help researchers organize their activities, track progress and manage deadlines in a centralized workspace.

## User Story

> As a researcher, I want to organize and track my research activities in a centralized workspace so that I can manage deadlines, monitor my progress, and keep track of pending work throughout the research process.

## Getting Started

**Requirements:** Docker with Docker Compose v2, and Bash (macOS, Linux or Windows with WSL or Git Bash).

From the repository root:

```bash
./init.sh
```

The script prepares the local configuration, generates the JWT signing key if needed, builds the containers and starts the application. Database migrations and demo data are handled automatically.

The local HTTPS certificate is self-signed, so the browser may display a certificate warning on first access.

### Available Services

| Service               | URL                                                                                  |
| --------------------- | ------------------------------------------------------------------------------------ |
| Application           | [https://localhost:8443](https://localhost:8443)                                     |
| Auth API — Swagger    | [https://localhost:8443/swagger/auth/](https://localhost:8443/swagger/auth/)         |
| Tasks API — Swagger   | [https://localhost:8443/swagger/tasks/](https://localhost:8443/swagger/tasks/)       |
| Database UI — Adminer | [http://127.0.0.1:8081](http://127.0.0.1:8081/?pgsql=db&username=labnote&db=labnote) |

Swagger shares the application's browser session: sign in to the application first, and its requests are made as that user.

### Demo Accounts

| Email                    | Password    | Tasks |
| ------------------------ | ----------- | ----: |
| `admin.demo@example.com` | `Admin123!` |    15 |
| `user.demo@example.com`  | `User123!`  |     5 |

Both accounts have the same permissions and independent task lists.

### Database Access

Sign in to Adminer with:

| Field    | Value                                    |
| -------- | ---------------------------------------- |
| System   | PostgreSQL                               |
| Server   | `db`                                     |
| Username | `labnote`                                |
| Password | `labnote` (configured in `.env`)         |
| Database | `labnote`                                |

These credentials are intended for local demonstration only.

### Useful Commands

```bash
docker compose logs -f  # View logs
docker compose down     # Stop the application and preserve data
```

### Manual Setup

Without Bash, copy `.env.example` to `.env`, set `JWT_SIGNING_KEY` to a securely generated random value of at least 32 characters, and run `docker compose up --build`.

## Features

- User registration, login and logout.
- Research task management with categories, statuses and due dates.
- List and Kanban views with drag-and-drop and optimistic updates.
- Session and task synchronization across browser tabs.
- User-specific data access and responsive UI.

## Architecture

The backend consists of two independently deployable REST APIs, each following Clean Architecture with separate Domain, Application and Infrastructure layers. Shared libraries provide reusable cross-cutting components.

![Architecture: the browser reaches Nginx and Adminer; Nginx forwards to the Auth and Tasks APIs; both APIs and Adminer use PostgreSQL](docs/architecture.svg)

Both APIs use a shared PostgreSQL database with separate DbContexts and migrations. The foreign key between tasks and users preserves referential integrity at the cost of independent data ownership.

## Technology Stack

| Backend                         | Frontend                     | Infrastructure  |
| ------------------------------- | ---------------------------- | --------------- |
| .NET 10 / ASP.NET Core          | Angular 22                   | PostgreSQL      |
| EF Core / ASP.NET Core Identity | NgRx SignalStore             | Docker Compose  |
| FluentValidation / xUnit / Moq  | Tailwind CSS 4 / Angular CDK | Nginx / Adminer |

## Security

- JWT authentication using `HttpOnly`, `Secure`, `SameSite=Strict` cookies.
- Resource-level authorization based on task ownership.
- CSRF protection through a required custom request header and same-origin access.
- Configurable sliding-window rate limiting by IP or authenticated user.
- Server-side validation, structured logging and standardized ProblemDetails responses.

The local Docker setup exposes only Nginx and Adminer on the loopback interface. Rate limits are process-local, and access tokens cannot be revoked before expiration in the current implementation.

## Testing

Run the backend unit tests with the .NET 10 SDK:

```bash
dotnet test backend/Labnote.slnx
```

The test suite covers domain rules, application services, infrastructure and API components.

## Documentation

- [Auth API](backend/src/Auth/README.md)
- [Tasks API](backend/src/Tasks/README.md)
- [Frontend](frontend/README.md)
- [Local development](docs/development.md)
- [Generative AI exercise](docs/genai.md)
