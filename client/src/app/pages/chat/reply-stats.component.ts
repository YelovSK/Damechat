import { Component, input, signal } from '@angular/core';
import type { Generation } from '@app/api/models';
import { DurationPipe } from '@app/ui/duration.pipe';
import { ReplyDetailsComponent } from './reply-details.component';

/** Which model wrote a reply and how long it took, with everything else about it on hover. */
@Component({
  selector: 'app-reply-stats',
  imports: [DurationPipe, ReplyDetailsComponent],
  host: {
    class: 'flex items-baseline gap-x-3',
    tabindex: '0',
    '(mouseenter)': 'isOpen.set(true)',
    '(mouseleave)': 'isOpen.set(false)',
    '(focus)': 'isOpen.set(true)',
    '(blur)': 'isOpen.set(false)',
  },
  styles: `
    :host {
      anchor-name: --reply-stats;
      anchor-scope: --reply-stats;
    }
  `,
  template: `
    <span class="truncate">
      <span class="mr-1.5 inline-block size-2" [style.background]="color()"></span>{{ generation().profileName }}
    </span>
    @if (generation().totalMs; as time) {
      <span>{{ time | duration }}</span>
    }
    @if (isOpen()) {
      <app-reply-details [generation]="generation()" />
    }
  `,
})
export class ReplyStatsComponent {
  readonly generation = input.required<Generation>();
  /** The color of the model. */
  readonly color = input.required<string | null>();

  protected readonly isOpen = signal(false);
}
