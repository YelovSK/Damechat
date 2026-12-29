import { afterNextRender, Component, computed, DestroyRef, ElementRef, inject, input, signal } from '@angular/core';

const pixelRatio = signal(devicePixelRatio);
// Zooming counts as resizing the window.
addEventListener('resize', () => pixelRatio.set(devicePixelRatio));

/** An image, or the first letter of the name without one. The size comes from the outside. */
@Component({
  selector: 'app-avatar',
  host: { class: 'block shrink-0 overflow-hidden bg-raised', 'aria-hidden': 'true' },
  template: `
    @if (!url()) {
      <span class="grid size-full place-items-center text-dim">{{ name()[0] }}</span>
    } @else if (fittingUrl(); as url) {
      <img class="size-full object-cover object-top" [src]="url" alt="" loading="lazy" decoding="sync" />
    }
  `,
})
export class AvatarComponent {
  readonly name = input.required<string>();
  /** Of a thumbnail. */
  readonly url = input.required<string | null>();

  private readonly size = signal({ width: 0, height: 0 }, { equal: (a, b) => a.width === b.width && a.height === b.height });

  /** Asks for as many pixels as the screen shows, because browsers shrink images badly. */
  protected readonly fittingUrl = computed(() => {
    const width = Math.round(this.size().width * pixelRatio());
    const height = Math.round(this.size().height * pixelRatio());
    return width && height ? `${this.url()}&width=${width}&height=${height}` : null;
  });

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const measure = () => {
      const { width, height } = element.getBoundingClientRect();
      this.size.set({ width, height });
    };
    const observer = new ResizeObserver(measure);
    // The observer alone would only add the image after everything around it has been painted.
    afterNextRender({
      read: () => {
        measure();
        observer.observe(element);
      },
    });
    inject(DestroyRef).onDestroy(() => observer.disconnect());
  }
}
