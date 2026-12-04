import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Modal } from './modal';

/** Asks before an action that cannot be undone. Cancel comes first, so it is what Enter lands on. */
@Component({
  selector: 'app-confirm-dialog',
  imports: [Modal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal [title]="title()" (dismissed)="cancelled.emit()">
      <p class="text-sm break-words text-slate-600">{{ message() }}</p>

      @if (error(); as error) {
        <p class="mt-4 rounded-md bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
          {{ error }}
        </p>
      }

      <div class="mt-6 flex justify-end gap-3">
        <button
          class="btn-secondary"
          type="button"
          [disabled]="pending()"
          (click)="cancelled.emit()"
        >
          Cancel
        </button>
        <button class="btn-danger" type="button" [disabled]="pending()" (click)="confirmed.emit()">
          {{ confirmLabel() }}
        </button>
      </div>
    </app-modal>
  `,
})
export class ConfirmDialog {
  readonly title = input.required<string>();
  readonly message = input.required<string>();
  readonly confirmLabel = input('Confirm');

  /** The confirmed action is running: both buttons wait for it. */
  readonly pending = input(false);

  /** Why the confirmed action failed. */
  readonly error = input<string | null>(null);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
}
