// What the tasks workspace keeps in localStorage: a display preference, and a mark that tells the
// user's other tabs their tasks changed. Never the tasks themselves, and nothing about the session.
// Storage can be unavailable (private browsing, quota), which only costs these conveniences.

export type TaskView = 'list' | 'board';

const VIEW_KEY = 'labnote.tasks.view';
const CHANGED_KEY_PREFIX = 'labnote.tasks.changed.';

/** The view the user last chose, for when the address does not name one. */
export function preferredTaskView(): TaskView {
  try {
    return localStorage.getItem(VIEW_KEY) === 'board' ? 'board' : 'list';
  } catch {
    return 'list';
  }
}

export function rememberTaskView(view: TaskView): void {
  try {
    localStorage.setItem(VIEW_KEY, view);
  } catch {
    // The choice still applies to this tab through its address.
  }
}

/** The key of a user's mark. One per user, so tabs signed in as someone else never react to it. */
export function tasksChangedKey(userId: string): string {
  return CHANGED_KEY_PREFIX + userId;
}

/**
 * Marks the user's tasks as changed. Other tabs see the `storage` event this causes; the tab that
 * writes does not. The value only has to differ from the last one for the event to fire.
 */
export function publishTasksChanged(userId: string): void {
  try {
    localStorage.setItem(
      tasksChangedKey(userId),
      `${Date.now()}-${Math.random().toString(36).slice(2)}`,
    );
  } catch {
    // Other tabs still catch up when they are next shown, through the refresh on return.
  }
}
