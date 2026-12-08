import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { APP_CONFIG } from '../api/app-config';

/** Not a secret: only says "a refresh cookie may exist", so guests never trigger a 401 on start. */
const SESSION_HINT_KEY = 'taskboard.hasSession';

/** Required by /auth/refresh and /auth/logout: a custom header forces a CORS preflight (CSRF, ADR-0004). */
const SCRIPT_HEADERS = new HttpHeaders({ 'X-TaskBoard-Client': '1' });

export interface CurrentUser {
  name: string;
  email: string;
}

interface TokenClaims extends CurrentUser {
  exp: number;
}

/**
 * The session (ADR-0004, OPT-09): the access token lives in memory only, so no script can lift it from storage.
 * The refresh token is an HttpOnly cookie the browser sends to /auth; a reload or an expired access token
 * gets a new one from /auth/refresh. The user is read from the token's claims; the API stays the authority.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(APP_CONFIG);
  private readonly router = inject(Router);

  private readonly token = signal<string | null>(null);
  private readonly claims = computed(() => readClaims(this.token()));
  private refreshing: Promise<boolean> | null = null;
  /** Bumped when a session ends, so a refresh that answers afterwards cannot bring it back. */
  private generation = 0;

  readonly user = computed<CurrentUser | null>(() => {
    const claims = this.claims();
    return claims ? { name: claims.name, email: claims.email } : null;
  });

  /** May be expired: the API answers 401 and the interceptor refreshes it. */
  accessToken(): string | null {
    return this.claims() ? this.token() : null;
  }

  isLoggedIn(): boolean {
    return this.claims() !== null;
  }

  async login(email: string, password: string): Promise<void> {
    const { token } = await firstValueFrom(
      this.http.post<{ token: string }>(
        `${this.config.usersApiUrl}/auth/login`,
        { email, password },
        // Credentials let the browser keep the refresh cookie from this cross-origin response.
        { withCredentials: true },
      ),
    );
    this.startSession(token);
  }

  /** Creates the account only; the caller logs in next, so it can tell the two failures apart. */
  async signUp(name: string, email: string, password: string): Promise<void> {
    await firstValueFrom(
      this.http.post(`${this.config.usersApiUrl}/users`, { name, email, password }),
    );
  }

  /** Runs once on start (app initializer), before the guards decide where the user goes. */
  async restoreSession(): Promise<void> {
    if (readHint()) {
      await this.refresh();
    }
  }

  /**
   * Trades the refresh cookie for a new access token. Callers in this tab share one request, and the Web Locks
   * API runs refreshes one tab at a time: two tabs sending the same cookie at once would look like token theft
   * and revoke every session (ADR-0004). Only a 401/403 ends the session; an API that is down keeps the hint.
   */
  refresh(): Promise<boolean> {
    const generation = this.generation;
    this.refreshing ??= withRefreshLock(() => this.requestRefresh())
      .then((token) => {
        if (generation !== this.generation) {
          // Logged out meanwhile: the cookie this response set must not outlive the logout.
          this.revokeOnServer();
          return false;
        }
        this.startSession(token);
        return true;
      })
      .catch((error: unknown) => {
        if (error instanceof HttpErrorResponse && (error.status === 401 || error.status === 403)) {
          this.endSession();
        }
        return false;
      })
      .finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  /** The refresh was refused: the session is over on the server already, so only forget it here. */
  sessionExpired(): void {
    this.endSession();
    void this.router.navigate(['/login']);
  }

  /** Revokes the refresh token on the server; the local session ends either way. */
  logout(): void {
    this.revokeOnServer();
    this.sessionExpired();
  }

  private async requestRefresh(): Promise<string> {
    const { token } = await firstValueFrom(
      this.http.post<{ token: string }>(`${this.config.usersApiUrl}/auth/refresh`, null, {
        withCredentials: true,
        headers: SCRIPT_HEADERS,
      }),
    );
    return token;
  }

  private revokeOnServer(): void {
    this.http
      .post(`${this.config.usersApiUrl}/auth/logout`, null, {
        withCredentials: true,
        headers: SCRIPT_HEADERS,
      })
      .subscribe({ error: () => undefined });
  }

  private startSession(token: string): void {
    this.token.set(token);
    writeHint(true);
  }

  private endSession(): void {
    this.generation++;
    this.token.set(null);
    writeHint(false);
  }
}

/** Cross-tab mutex where the browser has one (all current ones); jsdom and old browsers run directly. */
function withRefreshLock<T>(work: () => Promise<T>): Promise<T> {
  const locks = typeof navigator === 'undefined' ? undefined : navigator.locks;
  return locks ? locks.request('taskboard.refresh', work) : work();
}

function readHint(): boolean {
  try {
    return localStorage.getItem(SESSION_HINT_KEY) === '1';
  } catch {
    return false;
  }
}

/** Storage can throw (blocked cookies, private mode); the hint is only an optimisation. */
function writeHint(hasSession: boolean): void {
  try {
    if (hasSession) {
      localStorage.setItem(SESSION_HINT_KEY, '1');
    } else {
      localStorage.removeItem(SESSION_HINT_KEY);
    }
  } catch {
    // Without the hint, a reload simply asks the user to log in.
  }
}

function readClaims(token: string | null): TokenClaims | null {
  try {
    const payload = token?.split('.')[1];
    if (!payload) {
      return null;
    }
    const bytes = Uint8Array.from(
      atob(payload.replaceAll('-', '+').replaceAll('_', '/')),
      (c) => c.codePointAt(0) ?? 0,
    );
    const claims = JSON.parse(new TextDecoder().decode(bytes)) as Partial<TokenClaims>;
    return typeof claims.exp === 'number'
      ? { name: claims.name ?? '', email: claims.email ?? '', exp: claims.exp }
      : null;
  } catch {
    return null;
  }
}
