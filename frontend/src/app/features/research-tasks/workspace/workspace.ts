import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ConfirmDialog } from '../../../shared/ui/confirm-dialog';
import { Modal } from '../../../shared/ui/modal';
import { TaskView, rememberTaskView } from '../research-tasks.local-storage';
import { ResearchTasksStore } from '../research-tasks.store';
import { TaskForm } from '../task-form/task-form';

/**
 * The signed-in user's research tasks: the view chosen in the address (list or board), and the
 * dialogs to add, change and delete tasks, which both views share.
 */
@Component({
  selector: 'app-workspace',
  imports: [ConfirmDialog, Modal, RouterLink, RouterLinkActive, RouterOutlet, TaskForm],
  providers: [ResearchTasksStore],
  templateUrl: './workspace.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Workspace {
  protected readonly store = inject(ResearchTasksStore);

  // Choosing a view makes it the default for next time. Opening an address does not.
  protected readonly rememberView: (view: TaskView) => void = rememberTaskView;
}
