# Security checks

Evidence for the security of the APIs and the SPA (#46, OPT-13): dependency checks in CI, an OWASP ZAP baseline scan, and the OWASP API Security Top 10 (2023) mapped to the code and tests. Design decisions are in [ADR-0004](adr/0004-authentication.md).

## Vulnerable dependencies (CI)

Every pull request runs both checks; a High or Critical finding fails the build (`.github/workflows/ci.yml`).

| Check | Result on 2026-12-08 |
|---|---|
| `dotnet list package --vulnerable --include-transitive` | No vulnerable packages |
| `npm audit --audit-level=high` | 0 high/critical; 7 moderate, all in dev-only lint tooling (`typescript-eslint`), not shipped to the browser |

## Static analysis (SonarQube Cloud)

Every push to `main` and every pull request from this repository is analysed by [SonarQube Cloud](https://sonarcloud.io/project/overview?id=LucazDenadai_ballast-lane-tech-test): bugs, code smells, security hotspots and the test coverage of both stacks. A failed quality gate fails the CI job (#113).

Findings triaged instead of changed (ignored in `SonarQube.Analysis.xml`):

| Rule | Where | Why it is ignored |
|---|---|---|
| S2068 hard-coded password | `tests/**`, `DemoData.cs` | Test inputs, and the demo account whose password the README publishes on purpose. |
| S2325 make `DisposeAsync` static | `tests/**` | It implements xUnit's `IAsyncLifetime`; it cannot be static. |
| S8970 null-forgiving operator | all C# files | The rule says nullable warnings are off, but `Directory.Build.props` turns them on for every project. |
| S1135 TODO comment | `Application/Tasks` | It matches the status name `ToDo` in doc comments; there are no TODOs. |
| S1192 repeated literal | `tests/**` | A test reads better with its inputs written out. |
| S107 eight parameters | `TaskItem.cs` | The private constructor that rebuilds a task from its eight fields. |

## OWASP ZAP baseline scan

Passive scan (`zap-baseline.py`, image `ghcr.io/zaproxy/zaproxy:stable`) against the Docker Compose stack:

```bash
docker compose up -d --build
docker run --rm ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t http://host.docker.internal:5101/health -I
docker run --rm ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t http://host.docker.internal:5102/tasks -I
docker run --rm ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t http://host.docker.internal:4200/ -I
```

The scans ran without a token, so `/tasks` answered 401: they check headers and server configuration, not authenticated behaviour (that is covered by the tests below).

**First run:** 0 failures, but one **High** alert and several Medium/Low ones. **After the fixes (#96, #97):** no High alerts.

| Alert | Risk | Resolution |
|---|---|---|
| nginx version with known vulnerabilities (1.29.8: 4 high CVEs) | High | Fixed: `nginx:1.30-alpine` and `server_tokens off` |
| Content Security Policy not set (SPA) | Medium | Fixed: CSP with `script-src 'self'`; critical-CSS inlining turned off so no inline script is needed |
| Server leaks version (SPA) | Low | Fixed: `server_tokens off` |
| Permissions-Policy / COOP / CORP missing (SPA) | Low | Fixed: headers in `frontend/security-headers.conf` |
| `X-Content-Type-Options` / CORP missing (APIs) | Low | Fixed: `nosniff`, `Cross-Origin-Resource-Policy: same-origin`, `Cache-Control: no-store` on every API response, errors included (`ApiDefaults.cs`, `SecurityHeadersTests`) |
| CSP `style-src 'unsafe-inline'` (SPA) | Medium | **Accepted:** Angular and Angular Material add inline styles at runtime. Scripts stay strict (`script-src 'self'`), which is where XSS executes |
| Cross-Origin-Embedder-Policy missing (SPA) | Low | **Accepted:** the app needs no cross-origin isolation (no `SharedArrayBuffer`) |
| Dangerous JS functions (SPA bundle) | Low | **Accepted:** a pattern match inside the framework bundle; our application code (tests aside) has no `eval`, `new Function`, `innerHTML` writes or `bypassSecurityTrust` calls |
| Non-storable / storable content, modern web app | Informational | No action: API responses are `no-store` on purpose; static assets are cacheable |

## OWASP API Security Top 10 (2023)

| # | Risk | How it is handled | Evidence |
|---|---|---|---|
| API1 | Broken object level authorization | The owner id comes only from the access token; every query filters by owner; another user's task is a **404**, like a missing one | `TaskRepository.cs`; `TaskRepositoryTests` (`FindAsync_ReturnsTheTaskOnlyToItsOwner`, `DeleteAsync_DeletesOnlyTheOwnersTask`); `UpdateTaskHandlerTests.HandleAsync_WithAnotherUsersTaskOrAnUnknownId_ReturnsNotFound`; `curl` step 5 of the API demo in [presentation.md](presentation.md) |
| API2 | Broken authentication | JWT validated for issuer, audience, lifetime (15 min) and signature, HS256 only, key ≥ 256 bits checked at start-up; passwords hashed with PBKDF2 (ASP.NET Core Identity); policy 12–128 chars, upper, lower, digit, symbol, not the email name, not common; same message and similar time for unknown email and wrong password (a dummy hash is computed); refresh tokens (7 days) stored only as SHA-256 hashes, rotated on every use, reuse revokes every session of the user, sent only in an `HttpOnly`, `Secure`, `SameSite=Strict` cookie on `/auth`, whose endpoints also require a custom header (CSRF); the SPA keeps the access token in memory only | `JwtAuthentication.cs`, `LoginHandler.cs`, `PasswordPolicy.cs`, `RefreshSessionHandler.cs`, `RefreshCookie.cs`; `RefreshSessionHandlerTests`, `SessionEndpointsTests`, `RefreshTokenRepositoryTests`; `CurrentUserEndpointTests` (expired token, other signing key, deleted user → 401); `LoginEndpointTests.PostLogin_WithBadCredentials_Returns401WithTheSameGenericMessage` |
| API3 | Broken object property level authorization | Request DTOs only carry editable fields (`TaskRequest`: title, description, status, due date), so `Id`, `OwnerId` and timestamps cannot be mass-assigned; responses never expose the password hash (`UserView`: id, name, email) | `TaskRequest.cs`, `TaskView.cs`, `UserView.cs` |
| API4 | Unrestricted resource consumption | Field limits (title 200, description 2000, name 100, email 254, password 128) and Kestrel's default request size limit | `TaskItem.cs`, `PasswordPolicy.cs`, `User.cs`. **Gap:** no rate limiting and no pagination of `GET /tasks` (a personal board is small); next step: ASP.NET Core rate limiter on `/auth/login` and `/users` |
| API5 | Broken function level authorization | One role. `[Authorize]` on the whole Tasks controller and on `/users/me`; only sign-up, login and `/health` are public, on purpose | `TasksController.cs`, `UsersController.cs` |
| API6 | Unrestricted access to sensitive business flows | Sign-up and login are the only sensitive flows; duplicate emails are rejected by a unique index (409) | `UserRepository.cs`. **Gap:** no bot protection or throttling on sign-up/login (same next step as API4) |
| API7 | Server-side request forgery | Not applicable: the APIs make no outbound requests from user input | — |
| API8 | Security misconfiguration | CORS allows only the configured SPA origin (with credentials on the Users API only, for the refresh cookie); clients get generic `ProblemDetails` (no stack traces); OpenAPI and Swagger UI only when `OpenApi:Enabled` (Development, Docker demo; accepted for the demo, ADR-0007); hardening headers on every response. **Accepted for the demo:** demo-only secrets (database password, JWT signing key) are committed in `docker-compose.yml` and `appsettings.Development.json`; production values come from configuration, and Compose takes `JWT_SIGNING_KEY` to override the key. **Accepted for the local demo:** HTTP without TLS in Docker Compose (a deployment would terminate TLS at a proxy) | `ApiDefaults.cs`; `CorsPreflightTests`; ZAP results above |
| API9 | Improper inventory management | Two APIs, documented in the README with their ports; OpenAPI and Swagger UI only when `OpenApi:Enabled` (Development, Docker demo; ADR-0007); `/health` is the only extra endpoint | [README](../README.md) |
| API10 | Unsafe consumption of APIs | Not applicable: no third-party APIs are consumed | — |
