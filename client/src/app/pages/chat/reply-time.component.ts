import { DecimalPipe, PercentPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import type { Generation } from '@app/api/models';
import { DurationPipe } from '@app/ui/duration.pipe';

/** How long a reply took, with the rest of its statistics on hover. */
@Component({
  selector: 'app-reply-time',
  imports: [DecimalPipe, DurationPipe, PercentPipe],
  host: { class: 'group/time', tabindex: '0' },
  // Fixed, because the scrolling message list would cut it off.
  styles: `
    :host {
      anchor-name: --reply-time;
      anchor-scope: --reply-time;
    }

    .popup {
      position: fixed;
      position-anchor: --reply-time;
      position-area: bottom span-right;
      position-try-fallbacks: flip-block, flip-inline, flip-block flip-inline;
    }
  `,
  template: `
    {{ totalMs() | duration }}
    <span class="popup pointer-events-none z-10 my-1 hidden border border-line bg-raised px-2 py-1 whitespace-nowrap group-hover/time:grid group-focus/time:grid">
      @if (generation().firstTokenMs; as time) {
        <span>first token after {{ time | duration }}</span>
      } @else {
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
      @if (generation().provider; as provider) {
        <span>via {{ provider }}</span>
      }
    </span>
  `,
})
export class ReplyTimeComponent {
  readonly generation = input.required<Generation>();
  readonly totalMs = input.required<number>();

  /** Over the whole time, because hidden reasoning counts as tokens but comes before the first visible one. */
  protected readonly tokensPerSecond = computed(() => ((this.generation().completionTokens ?? 0) * 1000) / this.totalMs());
}
