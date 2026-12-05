# Labnote

A research task manager: sign up, sign in, and keep your research tasks in a list or on a Kanban board.

- **Backend**: .NET 10, two ASP.NET Core APIs (authentication and tasks) over a shared PostgreSQL database, with ASP.NET Core Identity, EF Core and FluentValidation.
- **Frontend**: Angular 22 with NgRx SignalStore, Tailwind CSS 4 and the Angular CDK for drag and drop.

## Repository layout

```
backend/
  src/
    Auth/
      Labnote.Auth.Api              /api/auth   (register, login, logout, current user)
      Labnote.Auth.Application      its use cases, DTOs, validators
      Labnote.Auth.Domain           users and the password policy
      Labnote.Auth.Infrastructure   EF Core, Identity, token generation
    Tasks/
      Labnote.Tasks.Api             /api/tasks  (CRUD on the signed-in user's tasks)
      Labnote.Tasks.Application     its use cases, DTOs, validators
      Labnote.Tasks.Domain          the research task and its rules
      Labnote.Tasks.Infrastructure  EF Core
    Shared/
      Labnote.Api.Common            what both APIs share: authentication, CSRF, errors, OpenAPI
      Labnote.Jwt                   the JWT settings the Auth API signs with and both APIs validate against
      Labnote.SharedKernel          the exceptions and validation helpers both applications use
  tests/                            unit tests in the same three folders, each project named after the one it covers
frontend/                           the Angular application (see frontend/README.md)
compose.yaml                        PostgreSQL for development
```

## Running it locally

You need the .NET 10 SDK, Node.js 22.22 or later, and Docker.

1. **Database**

   ```bash
   docker compose up -d
   ```

2. **Signing key.** Both APIs read the JWT signing key from user secrets. They share one secrets store, so set it once (any value of at least 32 characters):

   ```bash
   cd backend/src/Auth/Labnote.Auth.Api
   dotnet user-secrets set "Jwt:SigningKey" "<at least 32 characters>"
   ```

3. **Schema**

   ```bash
   cd backend
   dotnet tool restore
   dotnet ef database update --project src/Auth/Labnote.Auth.Infrastructure --startup-project src/Auth/Labnote.Auth.Api
   dotnet ef database update --project src/Tasks/Labnote.Tasks.Infrastructure --startup-project src/Tasks/Labnote.Tasks.Api
   ```

   Each API has its own migrations. Run the Auth API's first: tasks have a foreign key to its users table.

4. **APIs**, each in its own terminal:

   ```bash
   dotnet run --project backend/src/Auth/Labnote.Auth.Api      # http://localhost:5165
   dotnet run --project backend/src/Tasks/Labnote.Tasks.Api    # http://localhost:5035
   ```

   In development each serves Swagger UI at `/swagger`.

   To start with some data, see [Demo data](#demo-data).

5. **Frontend**

   ```bash
   cd frontend
   npm install
   npm start                                             # http://localhost:4200
   ```

   The development server proxies `/api/auth` and `/api/tasks` to the two APIs, so the browser only ever talks to one origin.

## Demo data

For development, the APIs can create two demo users with a set of research tasks each: tasks in every status and category, some overdue, some without a due date.

| Email                    | Password           | Tasks |
| ------------------------ | ------------------ | ----- |
| `ada.demo@example.com`   | `Ada-Demo-2026!`   | 15    |
| `grace.demo@example.com` | `Grace-Demo-2026!` | 5     |

Nothing is created unless `DemoData:Enabled` is `true`; it is `false` in both `appsettings.json` files. With the schema in place (step 3 above), turn it on for one run of each API, the Auth API first:

```bash
dotnet run --project backend/src/Auth/Labnote.Auth.Api -- --DemoData:Enabled=true
dotnet run --project backend/src/Tasks/Labnote.Tasks.Api -- --DemoData:Enabled=true
```

The Auth API creates the users and the Tasks API their tasks, each as it starts, so wait for the Auth API to be listening before starting the Tasks API. If the Tasks API starts first, it logs a warning and seeds nothing; start it again.

Running the seed again is harmless: a demo user that already exists is left as it is, and so is the task list of a demo user who has any tasks. These passwords are public, so never turn the setting on for a database that is reachable from outside.

## Tests

```bash
dotnet test backend/Labnote.slnx
cd frontend && npm test
```

## How it works

- **Session.** Logging in sets an `HttpOnly`, `Secure`, `SameSite=Strict` cookie that holds the access token. Scripts never see the token, and every tab of the browser shares the session. On startup the frontend asks the API who is signed in.
- **CSRF.** The APIs refuse any request that changes state unless it carries the header `X-Labnote-Request: 1`, which only the application's own pages can add.
- **Rate limiting.** Each API caps how often its endpoints may be called within a sliding window: registering and signing in are counted per IP address, everything behind a session per user. The limits are in each API's `appsettings.json` under `RateLimiting`; a request over its limit is answered with 429 and a `Retry-After` header.
- **Errors.** Both APIs answer every failure as RFC 9457 problem details; validation failures list their messages per field, and the frontend shows them under the matching inputs.
- **Validation.** The backend is the authority. The frontend applies the same rules first, so most mistakes are reported while typing.
- **Task state.** Tasks live only in memory, in a store that exists for as long as the tasks page does. PostgreSQL is the source of truth; nothing about tasks or the session's token is kept in browser storage.
- **Board.** Dragging a card to another column changes its status at once and saves it in the background. If the API refuses, the card goes back.
- **Several tabs.** After a confirmed change, a tab writes a per-user mark to `localStorage`. The user's other tabs see it and fetch the list again: at once if they are visible, otherwise when they are next shown.

## Known limitations

- Rate limits are counted in memory, per API process: they start over when an API restarts and are not shared between instances. The client address is the connection's, never a forwarding header, so behind a reverse proxy every client would be counted as one.
- The registration rules exist twice, in the backend and in the frontend, and have to be changed together.
- The order of the cards within a board column is the order of the list; it cannot be rearranged, because tasks have no position of their own.
- Dragging needs a pointer. With the keyboard, a task's status is changed through its edit form.
- The frontend has no unit tests beyond a smoke test of the root component.
