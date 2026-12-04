import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { AuthStore } from './auth.store';

const isApiUrl = (url: string): boolean => url.startsWith('/api/');

// These answer for themselves: a 401 from login is a wrong password, not a lost session.
const SESSIONLESS_URLS = ['/api/auth/login', '/api/auth/register', '/api/auth/logout'];

/**
 * Marks requests to the Labnote APIs as coming from this application. The browser attaches the
 * session cookie to a request whoever caused it, but only the application's own pages can add this
 * header, and the APIs refuse to change anything without it.
 */
export const csrfInterceptor: HttpInterceptorFn = (request, next) =>
  next(
    isApiUrl(request.url) ? request.clone({ setHeaders: { 'X-Labnote-Request': '1' } }) : request,
  );

/**
 * Ends the session when an API no longer accepts it.
 *
 * A 401 only counts for the session the request went out with. If the user has signed out or in
 * again by the time the answer arrives, it is about a session that is already over.
 */
export const unauthorizedInterceptor: HttpInterceptorFn = (request, next) => {
  const authStore = inject(AuthStore);
  const user = authStore.user();

  return next(request).pipe(
    tap({
      error: (error: unknown) => {
        if (
          error instanceof HttpErrorResponse &&
          error.status === HttpStatusCode.Unauthorized &&
          isApiUrl(request.url) &&
          !SESSIONLESS_URLS.includes(request.url) &&
          user !== null &&
          authStore.user() === user
        ) {
          authStore.expireSession();
        }
      },
    }),
  );
};
