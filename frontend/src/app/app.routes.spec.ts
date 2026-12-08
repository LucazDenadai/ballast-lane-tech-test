import { routes } from './app.routes';
import { authGuard, guestGuard } from './core/auth/auth.guards';

describe('routes', () => {
  const route = (path: string) => routes.find((r) => r.path === path);

  it('keeps /login for guests and /board for logged-in users', () => {
    expect(route('login')?.canActivate).toEqual([guestGuard]);
    expect(route('board')?.canActivate).toEqual([authGuard]);
  });
});
