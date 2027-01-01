import { Component, computed, input, signal } from '@angular/core';

const pixelRatio = signal(devicePixelRatio);
// Zooming counts as resizing the window.
addEventListener('resize', () => pixelRatio.set(devicePixelRatio));

/**
 * The size of a character's image in the list of chats, in CSS pixels. Messages crop the same image, so that it's
 * already loaded when a chat is opened from there.
 */
export const CHARACTER_AVATAR = { width: 48, height: 72 };

/** An image, or the first letter of the name without one. How big it is shown is up to the outside. */
@Component({
  selector: 'app-avatar',
  host: { class: 'block shrink-0 overflow-hidden bg-raised', 'aria-hidden': 'true' },
  template: `
    @if (fittingUrl(); as url) {
      <img class="size-full object-cover object-top" [src]="url" alt="" loading="lazy" decoding="sync" />
    } @else {
      <span class="grid size-full place-items-center text-dim">{{ name()[0] }}</span>
    }
  `,
})
export class AvatarComponent {
  readonly name = input.required<string>();
  /** Of a thumbnail. */
  readonly url = input.required<string | null>();

  /** The size of the image in CSS pixels. Measuring it instead would make the browser lay out messages it could skip. */
  readonly width = input.required<number>();
  readonly height = input.required<number>();

  /** Asks for as many pixels as the screen shows, because browsers shrink images badly. */
  protected readonly fittingUrl = computed(() => {
    const url = this.url();
    const toPixels = (length: number) => Math.round(length * pixelRatio());
    return url && `${url}&width=${toPixels(this.width())}&height=${toPixels(this.height())}`;
  });
}
