import { DecimalPipe, PercentPipe } from '@angular/common';
import { afterNextRender, Component, computed, ElementRef, inject, input } from '@angular/core';
import type { Generation } from '@app/api/models';
import { DurationPipe } from '@app/ui/duration.pipe';

/** Everything about how a reply was written, in a popup next to its stats. */
@Component({
  selector: 'app-reply-details',
  imports: [DecimalPipe, DurationPipe, PercentPipe],
  host: {
    class: 'pointer-events-none mx-0 my-1 grid border border-line bg-raised px-2 py-1 whitespace-nowrap text-dim',
    // Messages cut off everything that reaches out of them, except for popovers.
    popover: 'manual',
  },
  styles: `
    :host {
      inset: auto;
      position-anchor: --reply-stats;
      position-area: bottom span-right;
      position-try-fallbacks: flip-block, flip-inline, flip-block flip-inline;
    }
  `,
  template: `
    <span class="text-text">{{ generation().model }}</span>
    @if (generation().firstTokenMs; as time) {
      <span>first token after {{ time | duration }}</span>
    } @else if (generation().totalMs) {
      <span>nothing arrived</span>
    }
    @if (tokensPerSecond(); as speed) {
      <span>{{ speed | number: '1.0-1' }} tokens/s</span>
    }
    @if (generation().promptTokens; as prompt) {
      <span>prompt: {{ prompt }} tokens@if (generation().cachedTokens !== null) {, {{ generation().cachedTokens }} cached ({{ generation().cachedTokens! / prompt | percent }})}</span>
    }
    @if (generation().completionTokens; as completion) {
      <span>output: {{ completion }} tokens@if (generation().reasoningTokens; as reasoning) {, {{ reasoning }} reasoning}</span>
    }
    @if (generation().cost; as cost) {
      <span>cost: \${{ cost | number: '1.0-5' }}</span>
    }
    @if (generation().provider; as provider) {
      <span>via {{ provider }}</span>
    }
  `,
})
export class ReplyDetailsComponent {
  readonly generation = input.required<Generation>();

  /** Over the whole time, because hidden reasoning counts as tokens but comes before the first visible one. */
  protected readonly tokensPerSecond = computed(() => {
    const { completionTokens, totalMs } = this.generation();
    return completionTokens && totalMs ? (completionTokens * 1000) / totalMs : null;
  });

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    afterNextRender(() => element.showPopover());
  }
}
