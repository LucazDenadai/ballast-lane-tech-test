import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { APP_CONFIG } from '../api/app-config';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  const auth = { accessToken: vi.fn<() => string | null>(), logout: vi.fn() };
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

  it('logs out when an API rejects the token with 401', async () => {
    auth.accessToken.mockReturnValue('expired');

    const call = firstValueFrom(http.get('http://tasks/tasks'));
    backend
      .expectOne('http://tasks/tasks')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(auth.logout).toHaveBeenCalled();
  });

  it('does not log out on a 401 without a token (a failed login)', async () => {
    auth.accessToken.mockReturnValue(null);

    const call = firstValueFrom(http.post('http://users/auth/login', {}));
    backend
      .expectOne('http://users/auth/login')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(auth.logout).not.toHaveBeenCalled();
  });
});
