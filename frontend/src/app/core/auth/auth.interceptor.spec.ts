import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { APP_CONFIG } from '../api/app-config';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  const auth = {
    accessToken: vi.fn<() => string | null>(),
    refresh: vi.fn<() => Promise<boolean>>(),
    sessionExpired: vi.fn(),
  };
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        {
          provide: APP_CONFIG,
          useValue: { usersApiUrl: 'http://users', tasksApiUrl: 'http://tasks' },
        },
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('sends the access token to both APIs', () => {
    auth.accessToken.mockReturnValue('abc');

    void firstValueFrom(http.get('http://tasks/tasks'));
    void firstValueFrom(http.get('http://users/users/me'));

    expect(backend.expectOne('http://tasks/tasks').request.headers.get('Authorization')).toBe(
      'Bearer abc',
    );
    expect(backend.expectOne('http://users/users/me').request.headers.get('Authorization')).toBe(
      'Bearer abc',
    );
  });

  it('never sends the token to any other host', () => {
    auth.accessToken.mockReturnValue('abc');

    void firstValueFrom(http.get('http://tasks.evil/steal'));

    expect(backend.expectOne('http://tasks.evil/steal').request.headers.has('Authorization')).toBe(
      false,
    );
  });

  it('on a 401, refreshes the session once and retries with the new token', async () => {
    auth.accessToken.mockReturnValueOnce('expired').mockReturnValue('fresh');
    auth.refresh.mockResolvedValue(true);

    const call = firstValueFrom(http.get('http://tasks/tasks'));
    backend
      .expectOne('http://tasks/tasks')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    await vi.waitFor(() => expect(auth.refresh).toHaveBeenCalledTimes(1));
    const retry = backend.expectOne('http://tasks/tasks');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer fresh');
    retry.flush([]);

    await expect(call).resolves.toEqual([]);
    expect(auth.sessionExpired).not.toHaveBeenCalled();
  });

  it('does not refresh again when the retried call is also rejected', async () => {
    auth.accessToken.mockReturnValue('token');
    auth.refresh.mockResolvedValue(true);

    const call = firstValueFrom(http.get('http://tasks/tasks'));
    backend
      .expectOne('http://tasks/tasks')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    await vi.waitFor(() => expect(auth.refresh).toHaveBeenCalledTimes(1));
    backend
      .expectOne('http://tasks/tasks')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(auth.refresh).toHaveBeenCalledTimes(1);
  });

  it('ends the session when the refresh is refused', async () => {
    auth.accessToken.mockReturnValue('expired');
    auth.refresh.mockResolvedValue(false);

    const call = firstValueFrom(http.get('http://tasks/tasks'));
    backend
      .expectOne('http://tasks/tasks')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(auth.sessionExpired).toHaveBeenCalled();
  });

  it('leaves the /auth endpoints alone: a failed login or refresh is not retried', async () => {
    auth.accessToken.mockReturnValue('abc');

    const call = firstValueFrom(http.post('http://users/auth/login', {}));
    const login = backend.expectOne('http://users/auth/login');
    expect(login.request.headers.has('Authorization')).toBe(false);
    login.flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(auth.refresh).not.toHaveBeenCalled();
    expect(auth.sessionExpired).not.toHaveBeenCalled();
  });

  it('does not refresh on a 401 without a token (a guest)', async () => {
    auth.accessToken.mockReturnValue(null);

    const call = firstValueFrom(http.get('http://users/users/me'));
    backend
      .expectOne('http://users/users/me')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(auth.refresh).not.toHaveBeenCalled();
  });
});
