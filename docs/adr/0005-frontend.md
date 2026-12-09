# ADR-0005: Frontend — Angular with signals, Angular Material and the CDK

- **Status:** accepted
- **Date:** 2026-12-07
- **Resolves:** A-10 (UI part)
- **Covers:** TR-11, TR-12, FR-06, FR-07, TR-16, OPT-07

## Context

The backend must be integrated with a frontend framework of the candidate's choice (TR-11). The frontend must be responsive and user-friendly (FR-07), implement the CRUD of the use case (FR-06), and have cleanly organized components and state (TR-12). No browser console warnings is desired (TR-16).

ADR-0001: a personal task board with three status columns. ADR-0002: two APIs (Users, Tasks) on different base URLs, with CORS for the frontend origin. ADR-0004: JWT access token in `sessionStorage` (mandatory scope), refresh token in an `HttpOnly` cookie later (OPT-09, since done: the access token is now in memory only); a strong password policy whose rules the UI should show live.

## Considered options

1. **Angular** (latest stable, standalone components, signals).
   - Pro: TypeScript, dependency injection, router, typed reactive forms and `HttpClient` interceptors built in, so the frontend mirrors the backend's layered style; the CDK ships drag and drop for the board (OPT-07); very common alongside .NET.
   - Con: more boilerplate than React or Vue.
2. React + Vite + TypeScript.
   - Pro: popular, lightweight.
   - Con: routing, forms, HTTP and drag and drop are all third-party choices to make and justify.
3. Vue + Vite + TypeScript.
   - Pro: simple.
   - Con: same third-party choices; less common in .NET shops.

UI kit: **Angular Material** (accessible, responsive components, same team as the CDK) vs. Tailwind (more freedom, more styling work) vs. no kit.

State: **services with signals** vs. NgRx (too much ceremony for one entity) vs. plain RxJS subjects.

## Decision

**Angular** (latest stable) with **Angular Material** and the **Angular CDK**, TypeScript `strict`, standalone components, signals and the built-in control flow.

### Structure (TR-12)

```
frontend/src/app/
  core/          app-wide singletons
    auth/          AuthService (session, token), authInterceptor (Bearer header, 401 → refresh once and retry, then logout; OPT-09),
                   authGuard, guestGuard
    api/           API base URLs from runtime config, ProblemDetails → error mapping
  features/
    auth/          LoginPage, SignUpPage, PasswordChecklistComponent
    board/         BoardPage, BoardColumnComponent, TaskCardComponent, TaskFormDialogComponent,
                   TasksStore (signals), TasksApiService
  shared/        reusable presentational pieces (confirm dialog) and form helpers (form-errors)
```

- **Pages** (routed, smart) talk to stores/services. **Components** below them are presentational: `input()` / `output()` only, `OnPush`.
- **State:** `TasksStore` is an injectable service holding signals (`tasks`, `loading`, `error`) and computed signals for the three columns (sorted as in ADR-0001). It is the only place that calls `TasksApiService`. `AuthService` holds the current user as a signal.
- **HTTP:** typed DTOs per API; one interceptor adds the token and handles `401`; API validation errors (`ValidationProblemDetails`) are mapped onto form controls.
- **Forms:** typed reactive forms with the same rules as the backend (title length, due date not in the past, password policy) for instant feedback; the backend stays the authority.
- **Routes:** `/login`, `/sign-up` (guest only), `/board` (authenticated, lazy-loaded), `**` → `/board`.
- **Config:** API base URLs come from a runtime `config.json`, so the same build runs locally and in Docker Compose.

### Screens and UX (FR-06, FR-07)

- **Login / Sign-up:** field-level errors; sign-up shows the password policy as a live checklist; generic message on failed login.
- **Board:** three columns (To do, In progress, Done) side by side on desktop; on narrow screens (< 768 px) one column at a time, chosen with tabs. Header with user name and logout.
- **Task card:** title, due date (overdue visually marked, OPT-08), a status selector to move the card (mandatory path, keyboard accessible), and edit/delete actions.
- **Create/edit:** a dialog with the task form. **Delete:** a Material confirmation dialog (never `window.confirm`).
- **Feedback:** loading indicators, empty states per column, snackbar for success and errors, friendly message when an API is unreachable.
- **Drag and drop (OPT-07):** CDK `cdkDropListGroup` / `cdkDropList` / `cdkDrag` between columns; dropping calls the same status update as the selector. Added after the mandatory scope.

### Quality (TR-16)

- ESLint (angular-eslint) and Prettier; production build with no warnings.
- No errors or warnings in the browser console during the demo flow; checked before the presentation.

## Consequences

- The frontend architecture (core / features / shared, smart pages and presentational components, one store per feature) mirrors the backend's separation of concerns, which helps the presentation.
- Signals keep state simple and explicit; if the app grew, NgRx SignalStore would be the natural next step.
- Material gives responsive, accessible components quickly, at the cost of a recognizable Material look.
- Duplicating validation rules in the UI improves UX but means keeping both sides in sync; backend tests are the reference.
- Drag and drop is cheap thanks to the CDK, but the status selector remains, because CDK drag and drop alone is not keyboard accessible.
- The frontend calls two base URLs and both APIs must allow its origin (ADR-0002).
