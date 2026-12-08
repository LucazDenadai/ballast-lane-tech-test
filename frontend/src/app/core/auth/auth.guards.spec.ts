import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree } from '@angular/router';
import { authGuard, guestGuard } from './auth.guards';
import { AuthService } from './auth.service';

describe('auth guards', () => {
  function run(guard: typeof authGuard, loggedIn: boolean) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { isLoggedIn: () => loggedIn } },
      ],
    });
    const result = TestBed.runInInjectionContext(() => guard({} as never, {} as never));
    return result instanceof UrlTree ? TestBed.inject(Router).serializeUrl(result) : result;
  }

  it('authGuard lets a logged-in user through', () => expect(run(authGuard, true)).toBe(true));
  it('authGuard sends a guest to /login', () => expect(run(authGuard, false)).toBe('/login'));
  it('guestGuard lets a guest through', () => expect(run(guestGuard, false)).toBe(true));
  it('guestGuard sends a logged-in user to /board', () =>
    expect(run(guestGuard, true)).toBe('/board'));
});
