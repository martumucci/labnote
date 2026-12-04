/**
 * Turns the `returnUrl` query parameter into a path inside the app, falling back to the home page.
 *
 * The value comes from the address bar, so it is resolved the way the browser would resolve a link
 * and kept only if it stays on this origin. That drops absolute URLs, `//host`, `/\host` and
 * `javascript:` alike.
 */
export function toInternalUrl(returnUrl: string | undefined): string {
  try {
    const target = new URL(returnUrl ?? '/', location.origin);

    return target.origin === location.origin ? target.pathname + target.search + target.hash : '/';
  } catch {
    return '/';
  }
}
