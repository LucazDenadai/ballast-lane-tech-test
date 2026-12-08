import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { APP_CONFIG } from '../api/app-config';

const TOKEN_KEY = 'taskboard.accessToken';

export interface CurrentUser {
  name: string;
  email: string;
}

interface TokenClaims extends CurrentUser {
  exp: number;
}

/**
 * The session (ADR-0004, mandatory scope): the access token lives in sessionStorage, so it survives a reload
 * and is gone when the tab closes. The user is read from the token's claims; the API stays the authority.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(APP_CONFIG);
  private readonly router = inject(Router);

  private readonly token = signal(sessionStorage.getItem(TOKEN_KEY));
  private readonly claims = computed(() => readClaims(this.token()));

  /** Expiry is checked when the token changes (login, reload); a token that expires later ends with a 401. */
  readonly user = computed<CurrentUser | null>(() => {
    const claims = this.claims();
    return claims && !isExpired(claims) ? { name: claims.name, email: claims.email } : null;
  });

  /** Null once expired, so a dead token is never sent. */
  accessToken(): string | null {
    return this.isLoggedIn() ? this.token() : null;
  }

  /** Checked at navigation time, so an expired token counts as logged out. */
  isLoggedIn(): boolean {
    const claims = this.claims();
    return claims !== null && !isExpired(claims);
  }

  async login(email: string, password: string): Promise<void> {
    const { token } = await firstValueFrom(
      this.http.post<{ token: string }>(`${this.config.usersApiUrl}/auth/login`, {
        email,
        password,
      }),
    );
    sessionStorage.setItem(TOKEN_KEY, token);
    this.token.set(token);
  }

  /** Creates the account only; the caller logs in next, so it can tell the two failures apart. */
  async signUp(name: string, email: string, password: string): Promise<void> {
    await firstValueFrom(
      this.http.post(`${this.config.usersApiUrl}/users`, { name, email, password }),
    );
  }

  restoreSession(): Promise<void> {
    return Promise.reject(new Error('not implemented'));
  }

  refresh(): Promise<boolean> {
    return Promise.resolve(false);
  }

  sessionExpired(): void {
    throw new Error('not implemented');
  }

  logout(): void {
    sessionStorage.removeItem(TOKEN_KEY);
    this.token.set(null);
    void this.router.navigate(['/login']);
  }
}

function isExpired(claims: TokenClaims): boolean {
  return claims.exp * 1000 <= Date.now();
}

function readClaims(token: string | null): TokenClaims | null {
  try {
    const payload = token?.split('.')[1];
    if (!payload) {
      return null;
    }
    const bytes = Uint8Array.from(atob(payload.replace(/-/g, '+').replace(/_/g, '/')), (c) =>
      c.charCodeAt(0),
    );
    const claims = JSON.parse(new TextDecoder().decode(bytes)) as Partial<TokenClaims>;
    return typeof claims.exp === 'number'
      ? { name: claims.name ?? '', email: claims.email ?? '', exp: claims.exp }
      : null;
  } catch {
    return null;
  }
}
