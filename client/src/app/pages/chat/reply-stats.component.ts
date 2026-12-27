import { DecimalPipe, PercentPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import type { Generation } from '@app/api/models';
import { DurationPipe } from '@app/ui/duration.pipe';

/** Which model wrote a reply and how long it took, with everything else about it on hover. */
@Component({
  selector: 'app-reply-stats',
  imports: [DecimalPipe, DurationPipe, PercentPipe],
  host: { class: 'group/stats flex items-baseline gap-x-3', tabindex: '0' },
  // Fixed, because the scrolling message list would cut it off.
  styles: `
    :host {
      anchor-name: --reply-stats;
      anchor-scope: --reply-stats;
    }

    .popup {
      position: fixed;
      position-anchor: --reply-stats;
      position-area: bottom span-right;
      position-try-fallbacks: flip-block, flip-inline, flip-block flip-inline;
    }
  `,
  template: `
    <span class="truncate">
      <span class="mr-1.5 inline-block size-2" [style.background]="color()"></span>{{ generation().profileName }}
    </span>
    @if (generation().totalMs; as time) {
      <span>{{ time | duration }}</span>
    }
    <span class="popup pointer-events-none z-10 my-1 hidden border border-line bg-raised px-2 py-1 whitespace-nowrap group-hover/stats:grid group-focus/stats:grid">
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
    </span>
  `,
})
export class ReplyStatsComponent {
  readonly generation = input.required<Generation>();
  /** The color of the model. */
  readonly color = input.required<string | null>();

  /** Over the whole time, because hidden reasoning counts as tokens but comes before the first visible one. */
  protected readonly tokensPerSecond = computed(() => {
    const { completionTokens, totalMs } = this.generation();
    return completionTokens && totalMs ? (completionTokens * 1000) / totalMs : null;
  });
}
