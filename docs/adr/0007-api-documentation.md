# ADR-0007: API documentation — Swagger UI in Development and in the Docker demo

- **Status:** accepted (chosen by the user on 2026-12-08)
- **Date:** 2026-12-08
- **Resolves:** OPT-02
- **Covers:** TR-06, FR-10 (demo)

## Context

Both APIs generate an OpenAPI document with `Microsoft.AspNetCore.OpenApi`, but only in the `Development` environment, and there is no UI. Docker Compose runs the APIs as `Production`, so during the demo nothing about the APIs can be seen in a browser: `/openapi/v1.json` answers 404. The panel will look at endpoints, verbs and status codes (TR-06), and a clickable API helps the live demo (FR-10).

ADR-0002: two APIs sharing `TaskBoard.Api.Shared`. ADR-0004: JWT bearer access tokens; refresh and logout take an `HttpOnly` cookie and an `X-TaskBoard-Client` header. ADR-0003: Docker Compose is the reviewer setup.

## Considered options

1. **Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI`) over the built-in OpenAPI document.**
   - Pro: the UI everyone knows ("Swagger"); only the UI package, the document stays Microsoft's; an *Authorize* button for the bearer token.
   - Con: one more package.
2. Scalar.
   - Pro: modern UI. Con: less familiar to a .NET panel; same cost otherwise.
3. Full Swashbuckle (generator and UI).
   - Con: duplicates the built-in generator .NET 10 already ships.

Where it is exposed:

1. **Development and the Docker demo, behind a setting (`OpenApi:Enabled`), off by default.**
   - Pro: visible in the demo; a real deployment that does not set it exposes nothing.
2. Development only.
   - Con: nothing to show in the Docker demo.
3. Always on.
   - Con: publishes the API surface in production by default (OWASP API9).

## Decision

- `TaskBoard.Api.Shared` maps the OpenAPI document and Swagger UI when `OpenApi:Enabled` is `true`: at `/openapi/v1.json` and `/swagger` on each API.
- `appsettings.Development.json` and `docker-compose.yml` set it to `true`; the default (no setting) is `false`.
- The document declares the JWT bearer scheme, so *Authorize* in Swagger UI sends `Authorization: Bearer` to the protected endpoints.

## Consequences

- The demo can show every endpoint, its verbs, parameters and status codes, and call it, from a browser.
- The document is public wherever the setting is on; `docs/security.md` records this as accepted for the demo (API8/API9).
- Refresh and logout still need the custom header, which Swagger UI does not send; they are demonstrated through the SPA and `curl`.
