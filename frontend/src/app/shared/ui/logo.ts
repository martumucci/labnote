import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * The Labnote mark: an L whose two strokes are the same length, with a dot in the middle of the
 * square they outline. Square-cut and thin, so it reads as drawn with a ruler. It takes its size
 * from the host element and its colour from the text colour.
 */
@Component({
  selector: 'app-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-block' },
  template: `
    <svg class="size-full" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
      <!-- Both strokes are 18 long and 3 thick. They enclose a 15 by 15 square, centred on the dot. -->
      <path d="M3 3h3v15h15v3H3z" />
      <circle cx="13.5" cy="10.5" r="2.25" />
    </svg>
  `,
})
export class Logo {}
