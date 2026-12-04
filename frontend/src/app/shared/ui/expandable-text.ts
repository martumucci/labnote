import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  afterRenderEffect,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';

/**
 * A text kept to one line, cut with an ellipsis, that can be opened to read in full and closed
 * again. The control only appears when there is more than the line shows.
 */
@Component({
  selector: 'app-expandable-text',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  styles: `
    /* The underline is drawn as a background so it can grow from the left on hover. */
    .toggle {
      background-image: linear-gradient(currentColor, currentColor);
      background-repeat: no-repeat;
      background-position: 0 100%;
      background-size: 0 0.0625rem;
      transition: background-size 200ms ease-out;
    }

    .toggle:hover,
    .toggle:focus-visible {
      background-size: 100% 0.0625rem;
    }
  `,
  template: `
    <p
      class="text-sm text-slate-600"
      #paragraph
      [class]="expanded() ? 'break-words whitespace-pre-line' : 'truncate'"
    >
      {{ text() }}
    </p>

    @if (expanded() || overflows()) {
      <button
        class="toggle mt-1 pb-0.5 text-[0.625rem] font-semibold tracking-wider text-petrol-700 uppercase"
        type="button"
        [attr.aria-expanded]="expanded()"
        (click)="expanded.set(!expanded())"
      >
        {{ expanded() ? 'Show less' : 'Show more' }}
      </button>
    }
  `,
})
export class ExpandableText {
  readonly text = input.required<string>();

  protected readonly expanded = signal(false);

  /** The single line does not show everything: it is cut, or the text has more lines. */
  protected readonly overflows = signal(false);

  private readonly paragraph = viewChild.required<ElementRef<HTMLElement>>('paragraph');

  constructor() {
    // Only the closed line can say whether it cuts the text, so it is measured while closed:
    // again when the text changes, and when the space it has changes with the window.
    const measure = (): void => {
      if (!this.expanded()) {
        const paragraph = this.paragraph().nativeElement;

        this.overflows.set(
          paragraph.scrollWidth > paragraph.clientWidth || this.text().includes('\n'),
        );
      }
    };

    afterRenderEffect(measure);

    const resizes = new ResizeObserver(measure);
    afterNextRender(() => resizes.observe(this.paragraph().nativeElement));
    inject(DestroyRef).onDestroy(() => resizes.disconnect());
  }
}
