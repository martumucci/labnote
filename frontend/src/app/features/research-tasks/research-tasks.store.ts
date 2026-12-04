import { inject } from '@angular/core';
import { patchState, signalStore, withHooks, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EMPTY, catchError, exhaustMap, filter, fromEvent, pipe, switchMap, tap } from 'rxjs';
import { ApiError, toApiError } from '../../core/http/api-error';
import {
  CreateResearchTaskRequest,
  ResearchTask,
  ResearchTaskUpdate,
} from './research-task.models';
import { ResearchTasksService } from './research-tasks.service';

/** What the workspace has open on top of the task list. */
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
  dialog: TaskDialog | null;
  /** A create, update or delete request is in flight. */
  mutating: boolean;
  /** Why the last create, update or delete failed. */
  mutationError: ApiError | null;
}

const initialState: ResearchTasksState = {
  tasks: [],
  loading: false,
  loadError: null,
  loadedAt: null,
  dialog: null,
  mutating: false,
  mutationError: null,
};

// How old the list has to be before coming back to the tab fetches it again.
const REFRESH_AFTER_MS = 30_000;

/**
 * The state of the tasks workspace.
 *
 * It is provided by the workspace page instead of in root, so it is created with the page and
 * discarded with it. Signing out leaves the page, so no task, and no answer still on its way,
 * reaches the next user who signs in.
 */
export const ResearchTasksStore = signalStore(
  withState(initialState),
  withMethods((store, tasksService = inject(ResearchTasksService)) => {
    const open = (dialog: TaskDialog): void => patchState(store, { dialog, mutationError: null });

    const begin = (): void => patchState(store, { mutating: true, mutationError: null });

    const fail = (error: ApiError): void =>
      patchState(store, { mutating: false, mutationError: error });

    const withoutTask =
      (id: string) =>
      (state: ResearchTasksState): Partial<ResearchTasksState> => ({
        tasks: state.tasks.filter((task) => task.id !== id),
      });

    const loaded = (tasks: ResearchTask[]): void =>
      patchState(store, { tasks, loading: false, loadedAt: Date.now() });

    const isIdle = (): boolean => !store.loading() && !store.mutating();

    const isStale = (): boolean => {
      const loadedAt = store.loadedAt();

      return loadedAt !== null && Date.now() - loadedAt >= REFRESH_AFTER_MS;
    };

    return {
      load: rxMethod<void>(
        pipe(
          tap(() => patchState(store, { loading: true, loadError: null })),
          switchMap(() =>
            tasksService.getAll().pipe(
              tap(loaded),
              catchError((error: unknown) => {
                patchState(store, { loading: false, loadError: toApiError(error) });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),

      /**
       * Fetches the list again when the user comes back to the tab, in case it changed elsewhere.
       * Fed with the document's `visibilitychange` events.
       *
       * It stays out of the way: no loading state, no error if it fails, and it leaves the open
       * dialog alone. It only starts for a list that has gone stale while nothing else is running,
       * and its answer is dropped if a change was made in the meantime, since that answer may
       * predate the change.
       */
      _refreshOnReturn: rxMethod<Event>(
        pipe(
          filter(() => document.visibilityState === 'visible' && isStale() && isIdle()),
          exhaustMap(() => {
            const tasksBefore = store.tasks();

            return tasksService.getAll().pipe(
              filter(() => isIdle() && store.tasks() === tasksBefore),
              tap(loaded),
              catchError(() => EMPTY),
            );
          }),
        ),
      ),

      // Each change below ignores a repeated submission while its request is in flight, and applies
      // the API's answer to the list instead of fetching the list again.

      create: rxMethod<CreateResearchTaskRequest>(
        pipe(
          tap(begin),
          exhaustMap((request) =>
            tasksService.create(request).pipe(
              tap((created) =>
                patchState(store, (state) => ({
                  tasks: [created, ...state.tasks],
                  dialog: null,
                  mutating: false,
                })),
              ),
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
          tap(begin),
          exhaustMap(({ id, request }) =>
            tasksService.update(id, request).pipe(
              tap((updated) =>
                patchState(store, (state) => ({
                  tasks: state.tasks.map((task) => (task.id === id ? updated : task)),
                  dialog: null,
                  mutating: false,
                })),
              ),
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

      remove: rxMethod<string>(
        pipe(
          tap(begin),
          exhaustMap((id) => {
            const removed = (): void =>
              patchState(store, withoutTask(id), { dialog: null, mutating: false });

            return tasksService.delete(id).pipe(
              tap(removed),
              catchError((error: unknown) => {
                const apiError = toApiError(error);

                // A task that is already gone is as deleted as one this request removed.
                if (apiError.status === 404) {
                  removed();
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
    };
  }),
  withHooks({
    onInit(store) {
      store.load();

      // Unsubscribed, which removes the listener, when the store is destroyed with its page.
      store._refreshOnReturn(fromEvent(document, 'visibilitychange'));
    },
  }),
);
