import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth.store';

/** Who is signed in, and the way out. On small screens this page takes the place of the header's menu. */
@Component({
  selector: 'app-account',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="text-xl font-semibold text-slate-900">Account</h1>

    <!-- Laid out like a row of the task list: who on the left, the action on the right. -->
    <div
      class="mt-6 flex flex-col gap-4 rounded-lg border border-slate-200 bg-white p-4 sm:flex-row sm:items-center sm:justify-between"
    >
      <div class="min-w-0">
        <p class="text-xs text-slate-500">Signed in as</p>
        @if (store.user(); as user) {
          <p class="mt-1 font-medium break-words text-slate-900">{{ user.email }}</p>
        }
      </div>

      <button class="btn-secondary shrink-0" type="button" (click)="store.logout()">
        Sign out
      </button>
    </div>

    <a class="mt-6 inline-block text-sm font-medium text-petrol-700 underline" routerLink="/tasks">
      Back to tasks
    </a>
  `,
})
export class Account {
  protected readonly store = inject(AuthStore);
}
