# Labnote frontend

The Angular application. How to run the whole project is in the [repository README](../README.md).

## Commands

```bash
npm start        # development server on http://localhost:4200, proxying /api to the two APIs
npm run build    # production build into dist/
npm test         # unit tests (Vitest)
```

Node.js 22.22 or later is required.

## Structure

```
src/app/
  core/                       what the whole application relies on
    auth/                     session store, HTTP service, route guard, interceptors
    http/                     problem details -> the error shape the UI shows
    layout/                   the frame of the signed-in pages
  features/
    auth/                     sign-in and registration pages
    research-tasks/           the workspace: list and board views, task form, store
    account/                  who is signed in, and signing out
  shared/
    forms/                    choosing the message to show under a field
    ui/                       modal, confirmation dialog, expandable text, logo, password toggle
```

## Conventions

- Standalone components with `OnPush` change detection, signal inputs and outputs, and the built-in control flow.
- **Services** only talk HTTP. **Stores** (NgRx SignalStore, with `rxMethod` for requests) hold the state. **Components** render it; the ones under `shared/ui`, and the task list, board and form, take inputs and emit outputs without knowing about any store.
- Feature routes are lazy-loaded. The tasks store is provided by the workspace page, so it is created and destroyed with it and shared by the list and board views.
- Styling is Tailwind utilities, in `rem`. The few classes shared across pages (`btn-*`, `form-*`, the tooltip) are in `src/styles.css`.

## Where state lives

| Where            | What                                                                               |
| ---------------- | ---------------------------------------------------------------------------------- |
| Session cookie   | The access token. Set and deleted by the Auth API; scripts cannot read it.         |
| SignalStore      | The signed-in user; tasks, loading and error state, and the open dialog.           |
| `sessionStorage` | When this tab's session ends, so it can notice on time after a reload.             |
| `localStorage`   | The preferred task view, and the marks that tell other tabs something has changed. |
