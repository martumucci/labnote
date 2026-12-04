import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  input,
  output,
  viewChild,
} from '@angular/core';

/**
 * A modal dialog that is open for as long as it is rendered: put it in an `@if` and remove it to
 * close it.
 *
 * Escape only asks: the parent decides through `dismissed` whether the dialog goes away. A browser
 * may close the dialog anyway (a second Escape cannot be refused), so it is opened again for as
 * long as the parent keeps it.
 */
@Component({
  selector: 'app-modal',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog
      #dialog
      class="m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-lg overflow-y-auto rounded-lg bg-white p-6 shadow-xl backdrop:bg-slate-900/50"
      [attr.aria-label]="title()"
      (cancel)="$event.preventDefault(); dismissed.emit()"
      (close)="dialog.showModal()"
    >
      <h2 class="text-lg font-semibold text-slate-900">{{ title() }}</h2>

      <div class="mt-4">
        <ng-content />
      </div>
    </dialog>
  `,
})
export class Modal {
  readonly title = input.required<string>();

  /** The user pressed Escape. */
  readonly dismissed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterNextRender(() => this.dialog().nativeElement.showModal());
  }
}
