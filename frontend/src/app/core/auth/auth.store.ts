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
import {
  EMPTY,
  Observable,
  catchError,
  exhaustMap,
  filter,
  fromEvent,
  of,
  pipe,
  switchMap,
  tap,
} from 'rxjs';
import { ApiError, toApiError } from '../http/api-error';
import { AuthResponse, LoginRequest, RegisterRequest, User } from './auth.models';
import { AuthService } from './auth.service';

interface AuthState {
  /**
   * Who is signed in. The session itself is a cookie that the browser keeps for every tab and that
   * scripts cannot read, so the only way to know whose it is, or whether there is one, is to ask
   * the API.
   */
  user: User | null;
  /** When the session ends, where this tab knows: it started the session, or was told when it did. */
  expiresAt: string | null;
  /** A login or registration request is in flight. */
  pending: boolean;
  /** Why the last login or registration failed. */
  error: ApiError | null;
  /** The session ended because it expired or was rejected, not because the user signed out here. */
  sessionExpired: boolean;
}

// The one thing about the session this tab keeps across a reload: when it ends. Not a secret.
const EXPIRY_KEY = 'labnote.session';

// Written to localStorage when a session starts or ends, so the user's other tabs ask the API again.
// It says nothing about the session: the value only has to change for the tabs to be told.
const SESSION_CHANGED_KEY = 'labnote.session.changed';

// setTimeout fires immediately when asked to wait longer than this (about 24.8 days).
const MAX_TIMEOUT_MS = 2 ** 31 - 1;

const initialState: AuthState = {
  user: null,
  expiresAt: null,
  pending: false,
  error: null,
  sessionExpired: false,
};

function readStoredExpiry(): string | null {
  try {
    const stored = JSON.parse(sessionStorage.getItem(EXPIRY_KEY) ?? 'null') as {
      expiresAt?: unknown;
    } | null;

    if (typeof stored?.expiresAt === 'string' && !Number.isNaN(Date.parse(stored.expiresAt))) {
      return stored.expiresAt;
    }
  } catch {
    // Unreadable data is treated like none.
  }

  return null;
}

function storeExpiry(expiresAt: string | null): void {
  if (expiresAt === null) {
    sessionStorage.removeItem(EXPIRY_KEY);
  } else {
    sessionStorage.setItem(EXPIRY_KEY, JSON.stringify({ expiresAt }));
  }
}

/** What a page load starts from: when this tab's session ends, or the fact that it already has. */
function restoreExpiry(): Partial<AuthState> {
  const expiresAt = readStoredExpiry();

  if (expiresAt !== null && Date.parse(expiresAt) > Date.now()) {
    return { expiresAt };
  }

  storeExpiry(null);
  return { sessionExpired: expiresAt !== null };
}

function publishSessionChanged(): void {
  try {
    localStorage.setItem(
      SESSION_CHANGED_KEY,
      `${Date.now()}-${Math.random().toString(36).slice(2)}`,
    );
  } catch {
    // Other tabs still find out with their next request to the API.
  }
}

export const AuthStore = signalStore(
  { providedIn: 'root' },
  withState<AuthState>(() => ({ ...initialState, ...restoreExpiry() })),
  withComputed(({ user }) => ({
    isAuthenticated: computed(() => user() !== null),
    userId: computed(() => user()?.id ?? null),
  })),
  withMethods((store, authService = inject(AuthService)) => {
    // Counts the sessions this tab has seen start and end, so that an answer about an earlier one
    // can be told apart when it arrives late.
    let sessionCount = 0;

    const startSession = ({ expiresAt, user }: AuthResponse): void => {
      sessionCount++;
      storeExpiry(expiresAt);
      patchState(store, { user, expiresAt, pending: false, sessionExpired: false });
    };

    const endSession = (sessionExpired: boolean): void => {
      sessionCount++;
      storeExpiry(null);
      patchState(store, { ...initialState, sessionExpired });
    };

    /**
     * Asks the API whose session the browser holds and takes the answer as the truth: the session
     * can start, end or change hands in another tab without this one being involved.
     */
    const check = (): Observable<unknown> => {
      const session = sessionCount;

      return authService.getCurrentUser().pipe(
        tap((user) => {
          if (session !== sessionCount || store.user()?.id === user.id) {
            return;
          }

          if (store.user() === null) {
            // Signed in: here before a reload, or just now in another tab.
            patchState(store, { user, sessionExpired: false });
          } else {
            // Someone else signed in from another tab. What this tab knew about the old session's
            // end no longer applies.
            sessionCount++;
            storeExpiry(null);
            patchState(store, { user, expiresAt: null });
          }
        }),
        catchError((error: unknown) => {
          const { status } = toApiError(error);
          const hadSession = store.user() !== null || store.expiresAt() !== null;

          // 401: there is no session. 404: its user no longer exists. A 401 for a signed-in tab has
          // already ended the session in the interceptor, which this then sees as a later session.
          if (session === sessionCount && (status === 401 || status === 404) && hadSession) {
            endSession(true);
          }

          return EMPTY;
        }),
      );
    };

    const recheck = rxMethod<unknown>(pipe(switchMap(() => check())));

    // Login and registration differ only in the endpoint: both answer with a session.
    const authenticate = <TRequest>(send: (request: TRequest) => Observable<AuthResponse>) =>
      rxMethod<TRequest>(
        pipe(
          tap(() => patchState(store, { pending: true, error: null, sessionExpired: false })),
          exhaustMap((request) =>
            send(request).pipe(
              tap((response) => {
                startSession(response);
                publishSessionChanged();
              }),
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

      /**
       * Finds out, once, whether the browser already holds a session. The application waits for it
       * to complete before it starts, so the guards can decide without waiting themselves.
       */
      restore: (): Observable<unknown> => check(),

      /**
       * Has the API delete the session cookie, then forgets the session here. If the API cannot be
       * reached the cookie stays, and so would the session after a reload: nothing else can delete it.
       */
      logout: rxMethod<void>(
        pipe(
          exhaustMap(() =>
            authService.logout().pipe(
              catchError(() => of(undefined)),
              tap(() => {
                endSession(false);
                publishSessionChanged();
              }),
            ),
          ),
        ),
      ),

      /** Forgets a session the API no longer accepts. Its cookie is already expired or gone. */
      expireSession: (): void => endSession(true),

      clearError: (): void => patchState(store, { error: null }),

      /** Fed with the window's `storage` events: another tab started or ended a session. */
      _recheckOnChangeElsewhere: rxMethod<StorageEvent>(
        pipe(
          filter(
            (event) =>
              event.storageArea === localStorage &&
              event.key === SESSION_CHANGED_KEY &&
              event.newValue !== null,
          ),
          tap(() => recheck(null)),
        ),
      ),

      /**
       * The time this tab had for the session's end has come. Whether it really ended is the API's
       * call: another tab may have signed in again since, which gave the session a later end.
       */
      _expiryReached: (): void => {
        storeExpiry(null);
        patchState(store, { expiresAt: null });
        recheck(null);
      },
    };
  }),
  withHooks({
    onInit(store) {
      // Notice the end of the session when it is due, instead of at the next request.
      effect((onCleanup) => {
        const expiresAt = store.expiresAt();
        if (expiresAt === null) {
          return;
        }

        const remaining = Date.parse(expiresAt) - Date.now();
        if (remaining > MAX_TIMEOUT_MS) {
          return;
        }

        const timeout = setTimeout(() => store._expiryReached(), remaining);
        onCleanup(() => clearTimeout(timeout));
      });

      store._recheckOnChangeElsewhere(fromEvent<StorageEvent>(window, 'storage'));
    },
  }),
);
