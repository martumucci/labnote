import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Logo } from '../../shared/ui/logo';
import { AuthStore } from '../auth/auth.store';

/** The frame around every page that requires a session. */
@Component({
  selector: 'app-shell',
  imports: [Logo, NgTemplateOutlet, RouterLink, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="min-h-dvh bg-slate-50">
      <header class="border-b border-slate-200 bg-white">
        <ng-template #accountIcon>
          <svg
            class="size-6"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            stroke-width="1.5"
            stroke-linecap="round"
            stroke-linejoin="round"
            aria-hidden="true"
          >
            <path
              d="M15.75 6a3.75 3.75 0 1 1-7.5 0 3.75 3.75 0 0 1 7.5 0ZM4.501 20.118a7.5 7.5 0 0 1 14.998 0A17.933 17.933 0 0 1 12 21.75c-2.676 0-5.216-.584-7.499-1.632Z"
            />
          </svg>
        </ng-template>

        <!--
          As wide as the window. The outer two of the three columns are equally wide, so the brand
          sits in the true centre. The header is shorter on small screens to leave room for it.
        -->
        <div class="grid h-16 grid-cols-[1fr_auto_1fr] items-center md:h-24">
          <div></div>

          <a class="flex items-center gap-2 rounded-md md:gap-3" routerLink="/">
            <app-logo class="size-10 text-petrol-700 md:size-12" />
            <span class="text-2xl font-semibold tracking-tight text-slate-900">Labnote</span>
          </a>

          <!--
            A square as tall as the header with the account icon in its middle, which leaves the
            same space above, below and to the right of the icon whatever the header's height.
          -->
          <div class="flex aspect-square h-full items-center justify-center justify-self-end">
            <!-- Small screens have no room for a menu: there the icon opens the account page. -->
            <a
              class="flex size-9 items-center justify-center rounded-md text-slate-600 focus-visible:outline-2 focus-visible:outline-petrol-700 md:hidden"
              routerLink="/account"
              aria-label="Account"
            >
              <ng-container [ngTemplateOutlet]="accountIcon" />
            </a>

            <!--
              On larger screens it opens a menu, while the pointer is over it or the focus is inside
              it, so it also works with the keyboard.
            -->
            <div class="group relative hidden md:block">
              <button
                class="flex size-9 items-center justify-center rounded-md text-slate-600 group-focus-within:text-petrol-700 group-hover:text-petrol-700 focus-visible:outline-2 focus-visible:outline-petrol-700"
                type="button"
                aria-label="Account"
              >
                <ng-container [ngTemplateOutlet]="accountIcon" />
              </button>

              <!--
              Lined up with the icon's right edge: the icon is at the edge of the window, so there is
              no room to centre the menu under it. The padding bridges the gap to the icon, so the
              pointer can cross it.
            -->
              <div
                class="invisible absolute top-full right-0 z-10 pt-2 opacity-0 transition-opacity group-focus-within:visible group-focus-within:opacity-100 group-hover:visible group-hover:opacity-100"
              >
                <div class="w-64 rounded-lg border border-slate-200 bg-white py-1 shadow-lg">
                  <p class="border-b border-slate-200 px-4 py-3 text-sm">
                    <span class="block text-xs text-slate-500">Signed in as</span>
                    @if (store.user(); as user) {
                      <span
                        class="block truncate font-medium text-slate-900"
                        [title]="user.email"
                        >{{ user.email }}</span
                      >
                    }
                  </p>
                  <button
                    class="block w-full px-4 py-2.5 text-left text-sm font-medium text-slate-700 hover:bg-slate-100 focus-visible:bg-slate-100 focus-visible:outline-none"
                    type="button"
                    (click)="store.logout()"
                  >
                    Sign out
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </header>

      <main class="px-4 py-6 sm:px-6 lg:px-10">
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
