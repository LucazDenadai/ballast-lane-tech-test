import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { APP_CONFIG } from '../api/app-config';
import { AuthService } from './auth.service';
import { fakeJwt, inOneHour } from './fake-jwt';

const config = { usersApiUrl: 'http://users', tasksApiUrl: 'http://tasks' };
const SESSION_HINT = 'taskboard.hasSession';

describe('AuthService', () => {
  let http: HttpTestingController;

  function createService(): AuthService {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: APP_CONFIG, useValue: config },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AuthService);
  }

  const demoToken = () =>
    fakeJwt({ name: 'Zoë Demo', email: 'demo@taskboard.dev', exp: inOneHour() });

  beforeEach(() => {
    sessionStorage.clear();
    localStorage.clear();
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    http.verify();
  });

  it('logs in: keeps the token in memory only, with credentials so the refresh cookie is stored', async () => {
    const auth = createService();
    const token = demoToken();

    const login = auth.login('demo@taskboard.dev', 'Kanban#Board2026');
    const request = http.expectOne('http://users/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.body).toEqual({
      email: 'demo@taskboard.dev',
      password: 'Kanban#Board2026',
    });
    request.flush({ token, expiresAt: '2026-12-08T12:00:00Z' });
    await login;

    expect(auth.accessToken()).toBe(token);
    expect(auth.user()).toEqual({ name: 'Zoë Demo', email: 'demo@taskboard.dev' });
    expect(auth.isLoggedIn()).toBe(true);
    expect(JSON.stringify({ ...sessionStorage, ...localStorage })).not.toContain(token);
    expect(localStorage.getItem(SESSION_HINT)).toBe('1');
  });

  it('restores the session after a reload through the refresh cookie', async () => {
    localStorage.setItem(SESSION_HINT, '1');
    const auth = createService();
    const token = demoToken();

    const restore = auth.restoreSession();
    const refresh = http.expectOne('http://users/auth/refresh');
    expect(refresh.request.method).toBe('POST');
    expect(refresh.request.withCredentials).toBe(true);
    expect(refresh.request.headers.get('X-TaskBoard-Client')).toBe('1');
    refresh.flush({ token, expiresAt: '2026-12-08T12:00:00Z' });
    await restore;

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.accessToken()).toBe(token);
  });

  it('does not call the API on start without a session, so guests see no 401 in the console', async () => {
    const auth = createService();

    await auth.restoreSession();

    http.expectNone('http://users/auth/refresh');
    expect(auth.isLoggedIn()).toBe(false);
  });

  it('forgets the session hint when the refresh is refused', async () => {
    localStorage.setItem(SESSION_HINT, '1');
    const auth = createService();

    const restore = auth.restoreSession();
    http
      .expectOne('http://users/auth/refresh')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    await restore;

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem(SESSION_HINT)).toBeNull();
  });

  it('shares one refresh between callers that ask at the same time', async () => {
    const auth = createService();
    const token = demoToken();

    const first = auth.refresh();
    const second = auth.refresh();
    http.expectOne('http://users/auth/refresh').flush({ token, expiresAt: '2026-12-08T12:00:00Z' });

    expect(await first).toBe(true);
    expect(await second).toBe(true);
  });

  it('keeps the session hint when the refresh fails for another reason (API down)', async () => {
    localStorage.setItem(SESSION_HINT, '1');
    const auth = createService();

    const restore = auth.restoreSession();
    http.expectOne('http://users/auth/refresh').flush(null, { status: 503, statusText: 'Down' });
    await restore;

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem(SESSION_HINT)).toBe('1');
  });

  it('runs refreshes one at a time across tabs, so two tabs never send the same cookie at once', async () => {
    const request = vi.fn((_name: string, callback: () => Promise<unknown>) => callback());
    vi.stubGlobal('navigator', { ...navigator, locks: { request } });
    const auth = createService();

    const refresh = auth.refresh();
    await vi.waitFor(() =>
      expect(request).toHaveBeenCalledWith('taskboard.refresh', expect.any(Function)),
    );
    http.expectOne('http://users/auth/refresh').flush({ token: demoToken(), expiresAt: '' });

    expect(await refresh).toBe(true);
  });

  it('ignores a refresh that completes after logout', async () => {
    const auth = createService();
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const refresh = auth.refresh();
    const pending = http.expectOne('http://users/auth/refresh');
    auth.logout();
    http
      .expectOne('http://users/auth/logout')
      .flush(null, { status: 204, statusText: 'No Content' });
    pending.flush({ token: demoToken(), expiresAt: '' });
    await refresh;

    expect(auth.isLoggedIn()).toBe(false);
    // The late response set a new cookie: it is revoked too.
    http
      .expectOne('http://users/auth/logout')
      .flush(null, { status: 204, statusText: 'No Content' });
  });

  it('is not logged in with a malformed token', async () => {
    const auth = createService();

    const refresh = auth.refresh();
    http.expectOne('http://users/auth/refresh').flush({ token: 'not-a-jwt', expiresAt: '' });
    await refresh;

    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.user()).toBeNull();
  });

  it('signs up: creates the account without logging in', async () => {
    const auth = createService();

    const signUp = auth.signUp('Ana', 'ana@x.dev', 'Correct#Horse9');
    const create = http.expectOne('http://users/users');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual({
      name: 'Ana',
      email: 'ana@x.dev',
      password: 'Correct#Horse9',
    });
    create.flush(
      { id: '1', name: 'Ana', email: 'ana@x.dev' },
      { status: 201, statusText: 'Created' },
    );
    await signUp;

    expect(auth.isLoggedIn()).toBe(false);
  });

  it('logs out: revokes the refresh cookie, forgets the token and goes to the login screen', async () => {
    const auth = createService();
    const login = auth.login('demo@taskboard.dev', 'Kanban#Board2026');
    http.expectOne('http://users/auth/login').flush({ token: demoToken(), expiresAt: '' });
    await login;
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    auth.logout();

    const logout = http.expectOne('http://users/auth/logout');
    expect(logout.request.method).toBe('POST');
    expect(logout.request.withCredentials).toBe(true);
    expect(logout.request.headers.get('X-TaskBoard-Client')).toBe('1');
    logout.flush(null, { status: 204, statusText: 'No Content' });
    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem(SESSION_HINT)).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });

  it('ends an expired session locally, without calling the API', () => {
    const auth = createService();
    localStorage.setItem(SESSION_HINT, '1');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    auth.sessionExpired();

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem(SESSION_HINT)).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
