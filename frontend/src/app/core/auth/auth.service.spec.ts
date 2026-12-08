import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { APP_CONFIG } from '../api/app-config';
import { AuthService } from './auth.service';
import { fakeJwt, inOneHour } from './fake-jwt';

const config = { usersApiUrl: 'http://users', tasksApiUrl: 'http://tasks' };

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

  beforeEach(() => sessionStorage.clear());
  afterEach(() => http.verify());

  it('logs in: stores the token in sessionStorage and exposes the user from its claims', async () => {
    const auth = createService();
    const token = fakeJwt({ name: 'Zoë Demo', email: 'demo@taskboard.dev', exp: inOneHour() });

    const login = auth.login('demo@taskboard.dev', 'Kanban#Board2026');
    const request = http.expectOne('http://users/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      email: 'demo@taskboard.dev',
      password: 'Kanban#Board2026',
    });
    request.flush({ token, expiresAt: '2026-12-08T12:00:00Z' });
    await login;

    expect(sessionStorage.getItem('taskboard.accessToken')).toBe(token);
    expect(auth.accessToken()).toBe(token);
    expect(auth.user()).toEqual({ name: 'Zoë Demo', email: 'demo@taskboard.dev' });
    expect(auth.isLoggedIn()).toBe(true);
  });

  it('restores the session from sessionStorage after a page reload', () => {
    sessionStorage.setItem(
      'taskboard.accessToken',
      fakeJwt({ name: 'Demo', email: 'd@x.dev', exp: inOneHour() }),
    );

    expect(createService().isLoggedIn()).toBe(true);
  });

  it('is not logged in with an expired or malformed token', () => {
    sessionStorage.setItem(
      'taskboard.accessToken',
      fakeJwt({ name: 'Demo', email: 'd@x.dev', exp: 1 }),
    );
    const expired = createService();
    expect(expired.isLoggedIn()).toBe(false);
    expect(expired.accessToken()).toBeNull();
    expect(expired.user()).toBeNull();

    TestBed.resetTestingModule();
    sessionStorage.setItem('taskboard.accessToken', 'not-a-jwt');
    const auth = createService();
    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.user()).toBeNull();
  });

  it('signs up and then logs in with the same credentials', async () => {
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
    await Promise.resolve();
    http
      .expectOne('http://users/auth/login')
      .flush({ token: fakeJwt({ name: 'Ana', exp: inOneHour() }) });
    await signUp;

    expect(auth.isLoggedIn()).toBe(true);
  });

  it('logs out: forgets the token and goes to the login screen', () => {
    sessionStorage.setItem('taskboard.accessToken', fakeJwt({ name: 'Demo', exp: inOneHour() }));
    const auth = createService();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    auth.logout();

    expect(sessionStorage.getItem('taskboard.accessToken')).toBeNull();
    expect(auth.isLoggedIn()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
