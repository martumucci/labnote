import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ResearchTasksStore } from '../research-tasks.store';
import { TaskBoard } from './task-board';

/** The workspace's tasks as a board. */
@Component({
  selector: 'app-task-board-view',
  imports: [TaskBoard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-task-board
      [tasksByStatus]="store.tasksByStatus()"
      [busy]="store.mutating()"
      (moved)="store.move($event)"
      (edit)="store.startEdit($event)"
      (remove)="store.askToDelete($event)"
    />
  `,
})
export class TaskBoardView {
  protected readonly store = inject(ResearchTasksStore);
}
