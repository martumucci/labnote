import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * The frame of the sign-in and registration pages: a full-height panel on the right of the screen
 * for the form, and a decorative one beside it. On small screens the form takes the whole width.
 */
@Component({
  selector: 'app-auth-layout',
  imports: [RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    /*
     * The photo and the blue wash over it, as one layer that fades out towards the bottom-left
     * corner, which is left to the dots.
     */
    .photo {
      opacity: 0.8;
      mask-image: linear-gradient(to bottom left, black 60%, transparent 88%);
    }

    /* The person is on the right of the photo, so that is the side kept when the panel is narrow. */
    .photo img {
      object-position: 85% 35%;
    }

    /*
     * How strongly the photo is dyed in the panel's blue. At 1 only its shadows are left and its
     * white wall becomes the panel itself; lower lets its own greys through.
     */
    .tint {
      mix-blend-mode: multiply;
      opacity: 0.88;
    }

    /* A grid of dots in the current text colour, rising from the bottom-left corner. */
    .dots {
      background-image: radial-gradient(circle, currentColor 0.09375rem, transparent 0.125rem);
      background-size: 1.5rem 1.5rem;
      mask-image: radial-gradient(ellipse 90% 85% at 0% 100%, black 15%, transparent 72%);
    }
  `,
  template: `
    <main class="flex min-h-dvh">
      <div
        class="relative isolate hidden flex-1 overflow-hidden bg-linear-to-bl from-petrol-700 to-petrol-900 md:block"
        aria-hidden="true"
      >
        <!--
          Photo from Pexels (pexels.com/photo/3987112), free to use under the Pexels License.
          Cropped, turned to greyscale, and a label on the wall behind the head painted out.
        -->
        <div class="photo absolute inset-0">
          <img
            class="size-full object-cover grayscale"
            src="images/auth-panel.jpg"
            alt=""
            loading="lazy"
          />
          <div class="tint absolute inset-0 bg-petrol-700"></div>
        </div>
        <div class="dots absolute inset-0 text-petrol-300/50"></div>
      </div>

      <section
        class="flex min-h-dvh w-full flex-col justify-center bg-white px-6 py-10 sm:px-12 md:w-md md:shadow-xl"
      >
        <router-outlet />
      </section>
    </main>
  `,
})
export class AuthLayout {}
