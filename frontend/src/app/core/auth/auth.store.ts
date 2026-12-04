import { computed, effect, inject } from '@angular/core';
import {
  patchState,
  signalStore,
  withComputed,
  withHooks,
  withMethods,
  withState,
} from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EMPTY, Observable, catchError, exhaustMap, pipe, switchMap, tap } from 'rxjs';
import { ApiError, toApiError } from '../http/api-error';
import { AuthResponse, LoginRequest, RegisterRequest, User } from './auth.models';
import { AuthService } from './auth.service';

interface AuthState {
  accessToken: string | null;
  expiresAt: string | null;
  user: User | null;
  /** A login or registration request is in flight. */
  pending: boolean;
  /** Why the last login or registration failed. */
  error: ApiError | null;
  /** The session ended because its token expired or was rejected, not because the user signed out. */
  sessionExpired: boolean;
}

/** What survives a page reload. The user is fetched again from the API. */
type StoredSession = Pick<AuthResponse, 'accessToken' | 'expiresAt'>;

const SESSION_KEY = 'labnote.session';

// setTimeout fires immediately when asked to wait longer than this (about 24.8 days).
const MAX_TIMEOUT_MS = 2 ** 31 - 1;

const initialState: AuthState = {
  accessToken: null,
  expiresAt: null,
  user: null,
  pending: false,
  error: null,
  sessionExpired: false,
};

function readStoredSession(): StoredSession | null {
  try {
    const session = JSON.parse(
      sessionStorage.getItem(SESSION_KEY) ?? 'null',
    ) as Partial<StoredSession> | null;

    if (
      typeof session?.accessToken === 'string' &&
      typeof session.expiresAt === 'string' &&
      !Number.isNaN(Date.parse(session.expiresAt))
    ) {
      return { accessToken: session.accessToken, expiresAt: session.expiresAt };
    }
  } catch {
    // Unreadable data is treated like no session.
  }

  return null;
}

/** What a page load starts from: the stored session, or the fact that it expired in the meantime. */
function restoreSession(): Partial<AuthState> {
  const session = readStoredSession();

  if (session !== null && Date.parse(session.expiresAt) > Date.now()) {
    return session;
  }

  sessionStorage.removeItem(SESSION_KEY);
  return { sessionExpired: session !== null };
}

export const AuthStore = signalStore(
  { providedIn: 'root' },
  withState<AuthState>(() => ({ ...initialState, ...restoreSession() })),
  withComputed(({ accessToken }) => ({
    isAuthenticated: computed(() => accessToken() !== null),
  })),
  withMethods((store, authService = inject(AuthService)) => {
    const startSession = ({ accessToken, expiresAt, user }: AuthResponse): void => {
      const session: StoredSession = { accessToken, expiresAt };
      sessionStorage.setItem(SESSION_KEY, JSON.stringify(session));
      patchState(store, { accessToken, expiresAt, user, pending: false });
    };

    const endSession = (sessionExpired: boolean): void => {
      sessionStorage.removeItem(SESSION_KEY);
      patchState(store, { ...initialState, sessionExpired });
    };

    // Login and registration differ only in the endpoint: both answer with a session.
    const authenticate = <TRequest>(send: (request: TRequest) => Observable<AuthResponse>) =>
      rxMethod<TRequest>(
        pipe(
          tap(() => patchState(store, { pending: true, error: null, sessionExpired: false })),
          exhaustMap((request) =>
            send(request).pipe(
              tap((response) => startSession(response)),
              catchError((error: unknown) => {
                patchState(store, { pending: false, error: toApiError(error) });
                return EMPTY;
              }),
            ),
          ),
        ),
      );

    return {
      login: authenticate((request: LoginRequest) => authService.login(request)),
      register: authenticate((request: RegisterRequest) => authService.register(request)),
      loadCurrentUser: rxMethod<void>(
        pipe(
          switchMap(() => {
            const accessToken = store.accessToken();
            if (accessToken === null) {
              return EMPTY;
            }

            // The answer is about the session that asked. By the time it arrives, that session may
            // have ended or been replaced by another login, and then it must not touch the state.
            const isSameSession = (): boolean => store.accessToken() === accessToken;

            return authService.getCurrentUser().pipe(
              tap((user) => {
                if (isSameSession()) {
                  patchState(store, { user });
                }
              }),
              catchError((error: unknown) => {
                // A 401 already ended the session in the interceptor. A 404 means the token outlived its user.
                if (isSameSession() && toApiError(error).status === 404) {
                  endSession(true);
                }

                return EMPTY;
              }),
            );
          }),
        ),
      ),
      logout: (): void => endSession(false),
      expireSession: (): void => endSession(true),
      clearError: (): void => patchState(store, { error: null }),
    };
  }),
  withHooks({
    onInit(store) {
      // End the session the moment the token expires instead of waiting for an API to reject it.
      effect((onCleanup) => {
        const expiresAt = store.expiresAt();
        if (expiresAt === null) {
          return;
        }

        const remaining = Date.parse(expiresAt) - Date.now();
        if (remaining > MAX_TIMEOUT_MS) {
          return;
        }

        const timeout = setTimeout(() => store.expireSession(), remaining);
        onCleanup(() => clearTimeout(timeout));
      });
    },
  }),
);
