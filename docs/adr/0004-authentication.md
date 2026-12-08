# ADR-0004: Authentication — JWT access tokens, refresh tokens in PostgreSQL

- **Status:** accepted
- **Date:** 2026-12-07
- **Resolves:** A-04 (endpoint part), A-05, A-10 (credential handling part)
- **Covers:** FR-03, FR-04, FR-05, TR-07

## Context

Users must be able to sign up (FR-03) and log in (FR-04), and the users API must offer authorized and non-authorized endpoints (FR-05, TR-07). The mechanism is not specified (A-05), nor which endpoints are protected (A-04), nor how the frontend holds the credential (A-10).

ADR-0001: every task belongs to its owner, so all task endpoints need an authenticated user. ADR-0002: two hosts, the Users API and the Tasks API, which must not depend on each other at runtime. ADR-0003: one PostgreSQL database.

## Considered options

### Credential

1. **JWT bearer access token**, issued by the Users API and validated locally by both APIs.
   - Pro: stateless; the Tasks API needs no call or lookup to authenticate.
   - Con: a token cannot be revoked before it expires.
2. Cookie authentication.
   - Pro: browser-native, httpOnly.
   - Con: two APIs on different ports need shared cookie settings and CSRF protection.
3. ASP.NET Core Identity (full, or its API endpoints).
   - Pro: battle-tested, many features.
   - Con: its own tables and endpoints hide the business logic the exercise wants to see; heavy for this scope.

### Revocation / long sessions

1. Short-lived JWT only; logout discards the token in the browser.
2. **Short-lived JWT plus refresh tokens stored in PostgreSQL**, rotated on every use and revocable.
3. Refresh tokens or a token denylist in Redis.
   - Con: one more piece of infrastructure for no requirement; PostgreSQL is already there.

### Password hashing

1. **`PasswordHasher<T>` from `Microsoft.Extensions.Identity.Core`** (PBKDF2, versioned format), without the rest of Identity.
2. BCrypt / Argon2 via third-party packages.
3. A hand-rolled hash: rejected.

## Decision

### Access token (mandatory)

- JWT bearer, signed with HMAC-SHA256 using a key from configuration (at least 256 bits; never committed except a clearly marked development key).
- Issued by the Users API; validated by both APIs with the same issuer, audience, key and a small clock skew, configured once in `TaskBoard.Api.Shared`.
- Lifetime: 15 minutes. Claims: `sub` (user id), `email`, `name`, `jti`.
- The Tasks API takes the owner id only from `sub`.

### Endpoints (FR-05)

| API | Endpoint | Access |
|---|---|---|
| Users | `POST /users` — sign up | Public |
| Users | `POST /auth/login` — returns tokens | Public |
| Users | `GET /users/me` — current user | Authorized |
| Users | `POST /auth/refresh`, `POST /auth/logout` (OPT-09) | Public; authenticated by the refresh token |
| Users and Tasks | `GET /health` | Public |
| Tasks | all `/tasks` endpoints | Authorized |

### Passwords and sign-up

- Hashed with `PasswordHasher<T>` behind the `IPasswordHasher` port of `Application`. The hash never leaves `Infrastructure` or appears in any response or log.
- Email normalized to lower-case; a duplicate email returns `409 Conflict`.

### Password policy

A strong password is required. The rules live in `Domain`/`Application` (TR-09), are test-driven, and every violated rule is returned at once in the `400` response so the user can fix everything in one go:

| Rule | Why |
|---|---|
| 12–128 characters | Length is the main factor in resisting guessing; the upper bound limits hashing cost abuse. |
| At least one upper-case letter, one lower-case letter, one digit and one symbol | Explicit strength requirement for this product. |
| Not in a list of common passwords (e.g. `Password123!`) | Composition rules alone still accept the most-guessed passwords. |
| Does not contain the email's local part (`john` in `john@x.com`) | Prevents passwords derived from public data. |
| Leading/trailing spaces are not trimmed; any Unicode character is allowed | The password is used exactly as typed. |

The common-password list is a small embedded resource; checking breached-password services online is out of scope. The frontend shows the same rules as a live checklist while typing (ADR-0005), but the backend is the authority.

Note: NIST SP 800-63B advises against composition rules (upper/lower/digit/symbol) and favors length plus blocklists. Both are applied here because a visibly strong policy is a product requirement; dropping the composition rules later only means deleting one rule and its tests.

### Login errors

A wrong password and an unknown email return the same `401` with the same generic message, so the API does not reveal which emails exist.

### Refresh tokens (OPT-09: implemented in #18)

- Opaque random value (32 bytes, Base64URL). Only its SHA-256 hash is stored in `refresh_tokens` (ADR-0003); lifetime 7 days.
- Rotation: every `POST /auth/refresh` revokes the presented token and issues a new pair (`replaced_by_id` links them).
- Reuse detection: presenting an already revoked token revokes every active refresh token of that user (likely theft).
- `POST /auth/logout` revokes the presented token.
- Expired and revoked rows are ignored by queries; no cleanup job in this scope.
- Added during implementation (#101, #102), consistent with the above:
  - Revoking is one conditional `UPDATE ... WHERE revoked_at IS NULL`, so of two simultaneous refreshes with the same token only one wins; the loser is treated as reuse.
  - `/auth/refresh` and `/auth/logout` require an `X-TaskBoard-Client` header. A page on another `localhost` port is the same *site*, so `SameSite=Strict` alone would still send the cookie with its form post; the custom header forces a CORS preflight that such a page fails (CSRF).
  - The SPA keeps a non-secret `taskboard.hasSession` flag in `localStorage` and calls `/auth/refresh` on start only when it is set, so a guest never causes a `401` in the browser console.
  - CORS with credentials is enabled on the Users API only; the Tasks API uses bearer tokens alone.
  - Strict reuse detection means two tabs refreshing with the same cookie at once would revoke everything, so the SPA runs refreshes one tab at a time (Web Locks API). A refresh cut off mid-flight (page closed after the server rotated) still ends the session: the user logs in again, which fails safe.
  - Only a `401`/`403` from `/auth/refresh` ends the session in the SPA; an API that is down does not.

### Frontend credential handling (A-10)

- Mandatory scope (replaced by OPT-09 in #102): the access token was kept in `sessionStorage` (survives a page reload, cleared when the tab closes) and sent as `Authorization: Bearer`. When it expires (`401`), the user logs in again.
- With OPT-09 (current): the access token lives in memory only. The refresh token is set by the Users API as an `HttpOnly`, `Secure`, `SameSite=Strict` cookie scoped to `/auth`, so JavaScript can never read it. On page load or on a `401`, the frontend calls `/auth/refresh` to obtain a new access token. (Different `localhost` ports are the same *site*, so `SameSite=Strict` works in development; the Users API enables CORS with credentials for the frontend origin.)

## Consequences

- The Tasks API authenticates requests with no database lookup and no call to the Users API.
- A stolen access token is valid for at most 15 minutes; sessions last up to 7 days through the rotated refresh token (OPT-09, done in #18).
- The access token lives in memory only and the refresh token in an `HttpOnly` cookie, so XSS cannot lift either from storage (it could still act inside the open page; mitigated by Angular output encoding, no `innerHTML`, and the CSP).
- Refresh tokens add a table, two endpoints, rotation rules and tests (done after all mandatory work, CLAUDE.md rule 6).
- Using `PasswordHasher<T>` alone avoids Identity's schema while keeping a vetted hashing algorithm.
- The JWT signing key is shared by both APIs: rotating it requires restarting both.
- Every change in this area goes through `/security-review`.
