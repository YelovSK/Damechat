import { Component, input } from '@angular/core';

/** An image, or the first letter of the name without one. The size comes from the outside. */
@Component({
  selector: 'app-avatar',
  host: { class: 'block shrink-0 overflow-hidden bg-raised', 'aria-hidden': 'true' },
  template: `
    @if (url(); as url) {
      <img class="size-full object-cover object-top" [src]="url" alt="" loading="lazy" decoding="async" />
    } @else {
      <span class="grid size-full place-items-center text-dim">{{ name()[0] }}</span>
    }
  `,
})
export class AvatarComponent {
  readonly name = input.required<string>();
  readonly url = input.required<string | null>();
}
