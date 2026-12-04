import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ExpandableText } from '../../../shared/ui/expandable-text';
import {
  RESEARCH_TASK_CATEGORY_LABELS,
  RESEARCH_TASK_STATUS_LABELS,
  ResearchTask,
  ResearchTaskStatus,
} from '../research-task.models';

@Component({
  selector: 'app-task-list',
  imports: [DatePipe, ExpandableText],
  templateUrl: './task-list.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskList {
  readonly tasks = input.required<ResearchTask[]>();

  readonly edit = output<ResearchTask>();
  readonly remove = output<ResearchTask>();

  protected readonly statusLabels = RESEARCH_TASK_STATUS_LABELS;
  protected readonly categoryLabels = RESEARCH_TASK_CATEGORY_LABELS;

  protected readonly statusClasses: Record<ResearchTaskStatus, string> = {
    Pending: 'bg-slate-100 text-slate-700',
    InProgress: 'bg-blue-100 text-blue-800',
    Completed: 'bg-green-100 text-green-800',
  };
}
