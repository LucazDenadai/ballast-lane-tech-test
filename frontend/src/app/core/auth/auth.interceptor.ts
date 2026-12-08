import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { APP_CONFIG } from '../api/app-config';
import { AuthService } from './auth.service';

/**
 * Adds the Bearer token to calls to our two APIs only (ADR-0005). When an API rejects it with 401, the session
 * is refreshed once through the refresh cookie and the call retried; if that fails too, the session ends.
 * The /auth endpoints are left alone: their 401 means bad credentials or a dead session, not an old token.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const config = inject(APP_CONFIG);
  const isOurApi = [config.usersApiUrl, config.tasksApiUrl].some((url) =>
    request.url.startsWith(`${url}/`),
  );
  const token = auth.accessToken();

  if (!token || !isOurApi || request.url.startsWith(`${config.usersApiUrl}/auth/`)) {
    return next(request);
  }

  const withToken = (value: string | null): HttpRequest<unknown> =>
    value ? request.clone({ setHeaders: { Authorization: `Bearer ${value}` } }) : request;

  return next(withToken(token)).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse && error.status === 401)) {
        return throwError(() => error);
      }
      return from(auth.refresh()).pipe(
        switchMap((refreshed) => {
          if (!refreshed) {
            auth.sessionExpired();
            return throwError(() => error);
          }
          return next(withToken(auth.accessToken()));
        }),
      );
    }),
  );
};
