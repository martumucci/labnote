import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { AuthStore } from './auth.store';

// Login and registration are how a token is obtained, so they never carry one.
const ANONYMOUS_URLS = ['/api/auth/login', '/api/auth/register'];

const bearer = (accessToken: string): string => `Bearer ${accessToken}`;

/** Sends the access token with requests to the Labnote APIs that need it, and with nothing else. */
export const authTokenInterceptor: HttpInterceptorFn = (request, next) => {
  const accessToken = inject(AuthStore).accessToken();

  if (
    accessToken === null ||
    !request.url.startsWith('/api/') ||
    ANONYMOUS_URLS.includes(request.url)
  ) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: bearer(accessToken) } }));
};

/**
 * Ends the session when an API rejects its token.
 *
 * Must be listed after `authTokenInterceptor`, because it reads the header that interceptor adds:
 * a 401 only counts when the request carried the token of the session that is current when the
 * answer arrives. A failed login, or a late answer to a request from an earlier session, leaves
 * the session alone. Only API requests carry the token, so other 401s never match either.
 */
export const unauthorizedInterceptor: HttpInterceptorFn = (request, next) => {
  const authStore = inject(AuthStore);

  return next(request).pipe(
    tap({
      error: (error: unknown) => {
        const accessToken = authStore.accessToken();

        if (
          error instanceof HttpErrorResponse &&
          error.status === HttpStatusCode.Unauthorized &&
          accessToken !== null &&
          request.headers.get('Authorization') === bearer(accessToken)
        ) {
          authStore.expireSession();
        }
      },
    }),
  );
};
