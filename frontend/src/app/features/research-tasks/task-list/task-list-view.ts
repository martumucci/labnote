import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ResearchTasksStore } from '../research-tasks.store';
import { TaskList } from './task-list';

/** The workspace's tasks as a list. */
@Component({
  selector: 'app-task-list-view',
  imports: [TaskList],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (store.tasks().length === 0) {
      <div class="rounded-lg border border-dashed border-slate-300 bg-white px-4 py-10 text-center">
        <p class="text-sm text-slate-600">You have no research tasks yet.</p>
        <button
          class="mt-3 text-sm font-medium text-slate-900 underline"
          type="button"
          (click)="store.startCreate()"
        >
          Create your first task
        </button>
      </div>
    } @else {
      <app-task-list
        [tasks]="store.tasks()"
        (edit)="store.startEdit($event)"
        (remove)="store.askToDelete($event)"
      />
    }
  `,
})
export class TaskListView {
  protected readonly store = inject(ResearchTasksStore);
}
