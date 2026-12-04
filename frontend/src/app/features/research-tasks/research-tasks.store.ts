import { computed, inject } from '@angular/core';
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
  catchError,
  distinctUntilChanged,
  exhaustMap,
  filter,
  fromEvent,
  pipe,
  skip,
  switchMap,
  tap,
} from 'rxjs';
import { AuthStore } from '../../core/auth/auth.store';
import { ApiError, toApiError } from '../../core/http/api-error';
import {
  CreateResearchTaskRequest,
  RESEARCH_TASK_STATUSES,
  ResearchTask,
  ResearchTaskMove,
  ResearchTaskStatus,
  ResearchTaskUpdate,
} from './research-task.models';
import { publishTasksChanged, tasksChangedKey } from './research-tasks.local-storage';
import { ResearchTasksService } from './research-tasks.service';

/** What the workspace has open on top of the tasks. */
export type TaskDialog =
  | { kind: 'create' }
  | { kind: 'edit'; task: ResearchTask }
  | { kind: 'delete'; task: ResearchTask };

interface ResearchTasksState {
  /** Newest first, the order the API lists them in. */
  tasks: ResearchTask[];
  loading: boolean;
  /** Why the list could not be fetched. */
  loadError: ApiError | null;
  /** When the list was last fetched successfully, in epoch milliseconds. */
  loadedAt: number | null;
  /** Another tab changed the user's tasks and the list has not been fetched again since. */
  outdated: boolean;
  /** A background refresh is in flight. */
  refreshing: boolean;
  dialog: TaskDialog | null;
  /** A create, update, move or delete request is in flight. Only one runs at a time. */
  mutating: boolean;
  /** Why the last create, update, move or delete failed. */
  mutationError: ApiError | null;
}

const initialState: ResearchTasksState = {
  tasks: [],
  loading: false,
  loadError: null,
  loadedAt: null,
  outdated: false,
  refreshing: false,
  dialog: null,
  mutating: false,
  mutationError: null,
};

// How old the list has to be before coming back to the tab fetches it again.
const REFRESH_AFTER_MS = 30_000;

/**
 * The state of the tasks workspace, shared by its list and board views.
 *
 * It is provided by the workspace page instead of in root, so it is created with the page and
 * discarded with it. Signing out leaves the page, so no task, and no answer still on its way,
 * reaches the next user who signs in. If the session changes hands without the page being left,
 * because someone else signed in from another tab, the store starts over for them.
 *
 * The tasks live only here: the database is the source of truth and nothing is kept in browser
 * storage. What crosses to the user's other tabs is a mark saying that something changed, and
 * each tab then asks the API again.
 */
export const ResearchTasksStore = signalStore(
  withState(initialState),
  withComputed(({ tasks }) => ({
    /** The tasks of each status, in list order. Derived, so the board and the list cannot disagree. */
    tasksByStatus: computed(() => {
      const groups = Object.fromEntries(
        RESEARCH_TASK_STATUSES.map((status) => [status, [] as ResearchTask[]]),
      ) as Record<ResearchTaskStatus, ResearchTask[]>;

      for (const task of tasks()) {
        // A status this version does not know has no column to go in.
        groups[task.status]?.push(task);
      }

      return groups;
    }),
  })),
  withMethods(
    (store, tasksService = inject(ResearchTasksService), authStore = inject(AuthStore)) => {
      const open = (dialog: TaskDialog): void => patchState(store, { dialog, mutationError: null });

      const withoutTask =
        (id: string) =>
        (state: ResearchTasksState): Partial<ResearchTasksState> => ({
          tasks: state.tasks.filter((task) => task.id !== id),
        });

      const loaded = (tasks: ResearchTask[]): void =>
        patchState(store, { tasks, loading: false, loadedAt: Date.now() });

      const isVisible = (): boolean => document.visibilityState === 'visible';

      const isIdle = (): boolean => !store.loading() && !store.mutating();

      const isOld = (): boolean => {
        const loadedAt = store.loadedAt();

        return loadedAt !== null && Date.now() - loadedAt >= REFRESH_AFTER_MS;
      };

      /**
       * Fetches the list again in the background: no loading state, no error if it fails, and the
       * open dialog is left alone.
       *
       * It only runs for a loaded list, in a visible tab, while nothing else is running, and never
       * twice at once. Its answer is dropped if a change was made in the meantime, since it may
       * predate that change; the list then stays marked as outdated and is fetched again.
       */
      const refresh = rxMethod<void>(
        pipe(
          filter(() => store.loadedAt() !== null && isVisible() && isIdle() && !store.refreshing()),
          exhaustMap(() => {
            const wasOutdated = store.outdated();
            const tasksBefore = store.tasks();

            patchState(store, { refreshing: true, outdated: false });

            return tasksService.getAll().pipe(
              tap((tasks) => {
                if (isIdle() && store.tasks() === tasksBefore) {
                  loaded(tasks);
                } else {
                  patchState(store, { outdated: true });
                }

                patchState(store, { refreshing: false });
                catchUpSoon();
              }),
              catchError(() => {
                // Not retried by itself: the next return to the tab, or the next mark, tries again.
                patchState(store, { refreshing: false, outdated: wasOutdated || store.outdated() });
                return EMPTY;
              }),
            );
          }),
        ),
      );

      // Fetches the list if it is still marked as outdated: because the mark came while the tab was
      // busy, or while it was already fetching an answer that may be older than the mark.
      const catchUpSoon = (): void =>
        queueMicrotask(() => {
          if (store.outdated()) {
            refresh();
          }
        });

      const begin = (): void => patchState(store, { mutating: true, mutationError: null });

      const fail = (error: ApiError): void => {
        patchState(store, { mutating: false, mutationError: error });
        catchUpSoon();
      };

      /** After the API confirms a change: tell the user's other tabs, then catch up on theirs. */
      const confirmed = (): void => {
        const userId = authStore.userId();

        if (userId !== null) {
          publishTasksChanged(userId);
        }

        catchUpSoon();
      };

      // One change at a time, whichever kind: a second one is ignored until the first is answered.
      const whenFree = <T>() => filter<T>(() => !store.mutating());

      const load = rxMethod<void>(
        pipe(
          tap(() => patchState(store, { loading: true, loadError: null })),
          switchMap(() =>
            tasksService.getAll().pipe(
              tap((tasks) => {
                loaded(tasks);
                catchUpSoon();
              }),
              catchError((error: unknown) => {
                patchState(store, { loading: false, loadError: toApiError(error) });
                return EMPTY;
              }),
            ),
          ),
        ),
      );

      return {
        load,

        /**
         * Fed with the id of the signed-in user. When it changes to someone else's, everything here
         * belonged to the previous user: it is dropped and the new user's tasks are loaded.
         */
        _startOverForUser: rxMethod<string | null>(
          pipe(
            distinctUntilChanged(),
            skip(1),
            filter((userId) => userId !== null),
            tap(() => {
              patchState(store, initialState);
              load();
            }),
          ),
        ),

        /**
         * Fed with the document's `visibilitychange` events. Coming back to the tab fetches the list
         * if another tab marked it as outdated meanwhile, or if it is simply old.
         */
        _refreshOnReturn: rxMethod<Event>(
          pipe(
            filter(() => isVisible() && (store.outdated() || isOld())),
            tap(() => refresh()),
          ),
        ),

        /**
         * Fed with the window's `storage` events, which only report what other tabs wrote. When one
         * of them marks this user's tasks as changed, the list is fetched right away if this tab is
         * visible and free, and otherwise as soon as it is.
         */
        _refreshOnChangeElsewhere: rxMethod<StorageEvent>(
          pipe(
            filter((event) => {
              const userId = authStore.userId();

              return (
                userId !== null &&
                event.storageArea === localStorage &&
                event.key === tasksChangedKey(userId) &&
                event.newValue !== null
              );
            }),
            tap(() => {
              patchState(store, { outdated: true });
              refresh();
            }),
          ),
        ),

        // Each change below applies the API's answer to the list instead of fetching the list again.

        create: rxMethod<CreateResearchTaskRequest>(
          pipe(
            whenFree(),
            tap(begin),
            exhaustMap((request) =>
              tasksService.create(request).pipe(
                tap((created) => {
                  patchState(store, (state) => ({
                    tasks: [created, ...state.tasks],
                    dialog: null,
                    mutating: false,
                  }));
                  confirmed();
                }),
                catchError((error: unknown) => {
                  fail(toApiError(error));
                  return EMPTY;
                }),
              ),
            ),
          ),
        ),

        update: rxMethod<ResearchTaskUpdate>(
          pipe(
            whenFree(),
            tap(begin),
            exhaustMap(({ id, request }) =>
              tasksService.update(id, request).pipe(
                tap((updated) => {
                  patchState(store, (state) => ({
                    tasks: state.tasks.map((task) => (task.id === id ? updated : task)),
                    dialog: null,
                    mutating: false,
                  }));
                  confirmed();
                }),
                catchError((error: unknown) => {
                  const apiError = toApiError(error);

                  // The task no longer exists, so it leaves the list. The form stays open to say why.
                  if (apiError.status === 404) {
                    patchState(store, withoutTask(id));
                  }

                  fail(apiError);
                  return EMPTY;
                }),
              ),
            ),
          ),
        ),

        /**
         * Moves a task to another status. The board shows it there at once; if the API then refuses,
         * the list goes back to exactly what it was. Nothing else can change the list in between,
         * because no other change or refresh is applied while this one is in flight.
         */
        move: rxMethod<ResearchTaskMove>(
          pipe(
            whenFree(),
            filter(({ task, status }) => task.status !== status),
            exhaustMap(({ task, status }) => {
              const tasksBefore = store.tasks();
              const { id, title, description, category, dueDate } = task;

              patchState(store, {
                tasks: tasksBefore.map((other) => (other.id === id ? { ...task, status } : other)),
                mutating: true,
                mutationError: null,
              });

              return tasksService
                .update(id, { title, description, status, category, dueDate })
                .pipe(
                  tap((updated) => {
                    patchState(store, (state) => ({
                      tasks: state.tasks.map((other) => (other.id === id ? updated : other)),
                      mutating: false,
                    }));
                    confirmed();
                  }),
                  catchError((error: unknown) => {
                    const apiError = toApiError(error);

                    // Back to where it was, or out of the list if the task no longer exists.
                    patchState(store, {
                      tasks:
                        apiError.status === 404
                          ? tasksBefore.filter((other) => other.id !== id)
                          : tasksBefore,
                    });
                    fail(apiError);
                    return EMPTY;
                  }),
                );
            }),
          ),
        ),

        remove: rxMethod<string>(
          pipe(
            whenFree(),
            tap(begin),
            exhaustMap((id) => {
              const removed = (): void =>
                patchState(store, withoutTask(id), { dialog: null, mutating: false });

              return tasksService.delete(id).pipe(
                tap(() => {
                  removed();
                  confirmed();
                }),
                catchError((error: unknown) => {
                  const apiError = toApiError(error);

                  // A task that is already gone is as deleted as one this request removed.
                  if (apiError.status === 404) {
                    removed();
                    catchUpSoon();
                  } else {
                    fail(apiError);
                  }

                  return EMPTY;
                }),
              );
            }),
          ),
        ),

        startCreate: (): void => open({ kind: 'create' }),
        startEdit: (task: ResearchTask): void => open({ kind: 'edit', task }),
        askToDelete: (task: ResearchTask): void => open({ kind: 'delete', task }),

        /** Closes the open dialog, unless its request is still in flight and its outcome unknown. */
        closeDialog: (): void => {
          if (!store.mutating()) {
            patchState(store, { dialog: null, mutationError: null });
          }
        },

        /** Forgets the error of a change made without a dialog, such as a move on the board. */
        dismissError: (): void => patchState(store, { mutationError: null }),
      };
    },
  ),
  withHooks({
    onInit(store) {
      store.load();
      store._startOverForUser(inject(AuthStore).userId);

      // Both are unsubscribed, which removes the listeners, when the store is destroyed with its page.
      store._refreshOnReturn(fromEvent(document, 'visibilitychange'));
      store._refreshOnChangeElsewhere(fromEvent<StorageEvent>(window, 'storage'));
    },
  }),
);
