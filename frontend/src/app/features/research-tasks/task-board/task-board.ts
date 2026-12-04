import { CdkDrag, CdkDragDrop, CdkDropList, CdkDropListGroup } from '@angular/cdk/drag-drop';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import {
  RESEARCH_TASK_CATEGORY_LABELS,
  RESEARCH_TASK_STATUSES,
  RESEARCH_TASK_STATUS_LABELS,
  ResearchTask,
  ResearchTaskMove,
  ResearchTaskStatus,
} from '../research-task.models';

/** The tasks as one column per status. A task changes status by being dragged to another column. */
@Component({
  selector: 'app-task-board',
  imports: [CdkDrag, CdkDropList, CdkDropListGroup, DatePipe],
  templateUrl: './task-board.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskBoard {
  readonly tasksByStatus = input.required<Record<ResearchTaskStatus, ResearchTask[]>>();

  /** A change is being saved: nothing can be dragged until it is answered. */
  readonly busy = input(false);

  readonly moved = output<ResearchTaskMove>();
  readonly edit = output<ResearchTask>();
  readonly remove = output<ResearchTask>();

  protected readonly statuses = RESEARCH_TASK_STATUSES;
  protected readonly statusLabels = RESEARCH_TASK_STATUS_LABELS;
  protected readonly categoryLabels = RESEARCH_TASK_CATEGORY_LABELS;

  // The order inside a column is the list's order, so a drop only matters when it changes column.
  protected drop(event: CdkDragDrop<ResearchTaskStatus, ResearchTaskStatus, ResearchTask>): void {
    if (event.previousContainer !== event.container) {
      this.moved.emit({ task: event.item.data, status: event.container.data });
    }
  }
}
