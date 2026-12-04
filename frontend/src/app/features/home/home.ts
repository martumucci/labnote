import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Stands in for the research tasks feature, so there is a signed-in page to land on. */
@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="text-xl font-semibold text-slate-900">Research tasks</h1>
    <p class="mt-2 text-sm text-slate-600">Task management is not available yet.</p>
  `,
})
export class Home {}
