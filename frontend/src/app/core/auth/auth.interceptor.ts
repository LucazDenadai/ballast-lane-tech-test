import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { APP_CONFIG } from '../api/app-config';
import { AuthService } from './auth.service';

/** Adds the Bearer token to calls to our two APIs only, and logs out when they reject it (ADR-0005). */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const config = inject(APP_CONFIG);
  const token = auth.accessToken();
  const isOurApi = [config.usersApiUrl, config.tasksApiUrl].some((url) =>
    request.url.startsWith(`${url}/`),
  );

  if (!token || !isOurApi) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        auth.logout();
      }
      return throwError(() => error);
    }),
  );
};
