# Labnote — Frontend

The Labnote frontend is a single-page application built with Angular, providing a responsive workspace for managing research tasks through list and Kanban views.

## Technology Stack

- Angular 22
- TypeScript
- NgRx SignalStore
- RxJS
- Tailwind CSS 4
- Angular CDK

## Architecture

The application follows a feature-based architecture, separating authentication, task management and shared components.

The implementation uses:

- Standalone components.
- Angular signals and computed state.
- OnPush change detection.
- Typed reactive forms.
- Functional route guards and HTTP interceptors.
- Reusable UI components.

HTTP services are responsible for API communication, stores manage application state and coordinate operations, and components handle presentation and user interaction.

## State Management

NgRx SignalStore manages authentication and task state.

The authentication store is available throughout the application, while the task store is scoped to the workspace.

Both the list and Kanban views consume the same task store, avoiding duplicated state and unnecessary API requests when switching between views.

PostgreSQL remains the source of truth. Task data is kept in memory rather than persisted in browser storage.

## Authentication

Authentication relies on the HttpOnly session cookie issued by the Auth API.

The frontend does not read, store or manually attach JWT access tokens. The browser manages the cookie automatically.

On application startup, the authentication store requests the current user to restore the session.

Protected routes require an authenticated session. HTTP interceptors handle authentication failures and attach the CSRF header to every API request; the APIs require it on state-changing ones.

## Task Management

The workspace provides two complementary views:

- **List:** research tasks displayed with their properties and available actions.
- **Kanban:** research tasks grouped by status, with drag-and-drop interactions.

Both views share the same forms and task management operations.

### Optimistic Updates

Moving a task between Kanban columns updates the local state immediately while the API request runs in the background.

If the request fails, the previous state is restored.

This provides a responsive user experience without compromising consistency with the backend.

### Cross-Tab Synchronization

Browser tabs share the authentication session through cookies.

Task changes are synchronized through per-user invalidation markers stored in `localStorage` and browser storage events.

Visible tabs refresh their task list when a change is detected. Background tabs refresh when they become visible again.

Neither task records nor authentication tokens are stored in `localStorage`.

## Forms and Validation

Task and authentication forms use typed reactive forms with client-side validation and field-level feedback.

Backend validation errors are mapped to the corresponding form fields.

The backend remains the authority for validation and domain rules.

## API Communication

The frontend uses relative API URLs:

- `/api/auth`
- `/api/tasks`

During local development, the Angular development server proxies requests to the corresponding APIs.

In Docker, Nginx serves the compiled application and acts as a reverse proxy, keeping the frontend and both APIs under the same origin.

## Running Locally

From the frontend directory:

```bash
npm ci
npm start
```

The application is available at http://localhost:4200.

Both backend APIs must be running. See the [local development guide](../docs/development.md) for complete setup instructions.

## Production Build

```bash
npm run build
```

The Docker configuration uses a multi-stage build. Node.js compiles the application, and Nginx serves the resulting static files without requiring a Node.js runtime.

## Known Limitations

- Task ordering within Kanban columns is not independently configurable.
- Concurrent task modifications follow the backend's last-write-wins behavior.
- Keyboard users change task status through the edit form rather than drag and drop.
- Automated frontend test coverage is limited to the existing root component smoke test.

## Documentation

- [Main README](../README.md)
- [Auth API](../backend/src/Auth/README.md)
- [Tasks API](../backend/src/Tasks/README.md)
