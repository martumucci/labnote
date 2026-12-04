import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthStore } from '../auth/auth.store';

/** The frame around every page that requires a session. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="min-h-dvh bg-slate-50">
      <header class="border-b border-slate-200 bg-white">
        <div class="mx-auto flex max-w-5xl items-center justify-between gap-4 px-4 py-3">
          <span class="text-lg font-semibold text-slate-900">Labnote</span>

          <div class="flex min-w-0 items-center gap-3">
            @if (store.user(); as user) {
              <span class="truncate text-sm text-slate-600">{{ user.email }}</span>
            }

            <button
              class="shrink-0 rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100"
              type="button"
              (click)="store.logout()"
            >
              Sign out
            </button>
          </div>
        </div>
      </header>

      <main class="mx-auto max-w-5xl px-4 py-6">
        <router-outlet />
      </main>
    </div>
  `,
})
export class Shell {
  protected readonly store = inject(AuthStore);
  private readonly router = inject(Router);

  constructor() {
    // Signing out, an expired token and a rejected token all end the session the same way.
    effect(() => {
      if (!this.store.isAuthenticated()) {
        this.router.navigateByUrl('/login');
      }
    });
  }
}
