import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ConfirmDialog } from '../../../shared/ui/confirm-dialog';
import { Modal } from '../../../shared/ui/modal';
import { ResearchTasksStore } from '../research-tasks.store';
import { TaskForm } from '../task-form/task-form';
import { TaskList } from '../task-list/task-list';

/** The signed-in user's research tasks: the list, and the dialogs to add, change and delete them. */
@Component({
  selector: 'app-workspace',
  imports: [ConfirmDialog, Modal, TaskForm, TaskList],
  providers: [ResearchTasksStore],
  templateUrl: './workspace.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Workspace {
  protected readonly store = inject(ResearchTasksStore);
}
