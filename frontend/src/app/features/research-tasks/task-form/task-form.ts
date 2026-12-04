import { ChangeDetectionStrategy, Component, effect, inject, input, output } from '@angular/core';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { ApiError } from '../../../core/http/api-error';
import { fieldError } from '../../../shared/forms/field-error';
import {
  CreateResearchTaskRequest,
  RESEARCH_TASK_CATEGORIES,
  RESEARCH_TASK_CATEGORY_LABELS,
  RESEARCH_TASK_STATUSES,
  RESEARCH_TASK_STATUS_LABELS,
  ResearchTask,
  ResearchTaskCategory,
  ResearchTaskStatus,
  ResearchTaskUpdate,
} from '../research-task.models';

// The same limits the API enforces (backend: ResearchTask).
const TITLE_MAX_LENGTH = 150;
const DESCRIPTION_MAX_LENGTH = 2000;

/** Like the API, counts a title made only of spaces as missing. */
const notBlank: ValidatorFn = (control) =>
  String(control.value).trim() === '' ? { required: true } : null;

/** The form for a task: creates one, or edits the one it is given. */
@Component({
  selector: 'app-task-form',
  imports: [ReactiveFormsModule],
  templateUrl: './task-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskForm {
  /** The task to edit. Without one the form creates a task, which has no status to choose yet. */
  readonly task = input<ResearchTask | null>(null);

  /** The submitted request is in flight. */
  readonly saving = input(false);

  /** Why the submitted request failed. */
  readonly error = input<ApiError | null>(null);

  readonly created = output<CreateResearchTaskRequest>();
  readonly updated = output<ResearchTaskUpdate>();
  readonly cancelled = output<void>();

  protected readonly titleMaxLength = TITLE_MAX_LENGTH;
  protected readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;

  protected readonly statuses = RESEARCH_TASK_STATUSES;
  protected readonly statusLabels = RESEARCH_TASK_STATUS_LABELS;
  protected readonly categories = RESEARCH_TASK_CATEGORIES;
  protected readonly categoryLabels = RESEARCH_TASK_CATEGORY_LABELS;

  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly form = this.formBuilder.group({
    title: ['', [notBlank, Validators.maxLength(TITLE_MAX_LENGTH)]],
    description: ['', Validators.maxLength(DESCRIPTION_MAX_LENGTH)],
    status: this.formBuilder.control<ResearchTaskStatus>('Pending'),
    category: this.formBuilder.control<ResearchTaskCategory>('Other'),
    dueDate: [''],
  });

  constructor() {
    effect(() => {
      const task = this.task();

      this.form.reset(
        task
          ? {
              title: task.title,
              description: task.description ?? '',
              status: task.status,
              category: task.category,
              dueDate: task.dueDate ?? '',
            }
          : undefined,
      );
    });
  }

  protected errorFor(field: 'title' | 'description'): string | null {
    return fieldError(this.form.controls[field], this.error()?.fieldErrors[field]);
  }

  protected submit(): void {
    if (this.saving()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { title, description, status, category, dueDate } = this.form.getRawValue();

    // Sent the way the API keeps it: text trimmed, and an empty description or date as none.
    const details: CreateResearchTaskRequest = {
      title: title.trim(),
      description: description.trim() || null,
      category,
      dueDate: dueDate || null,
    };

    const task = this.task();

    if (task) {
      this.updated.emit({ id: task.id, request: { ...details, status } });
    } else {
      this.created.emit(details);
    }
  }
}
