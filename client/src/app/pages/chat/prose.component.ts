import { Component, computed, input } from '@angular/core';
import { parseProse } from './prose';

@Component({
  selector: 'app-prose',
  host: { class: 'block font-prose text-prose wrap-anywhere whitespace-pre-wrap' },
  // On one line because the host keeps whitespace.
  template: `@for (span of spans(); track $index) {<span [class]="span.isDialogue ? 'text-dialogue' : 'text-narration'" [class.italic]="span.isItalic" [class.font-bold]="span.isBold">{{ span.text }}</span>}`,
})
export class ProseComponent {
  readonly text = input.required<string>();
  protected readonly spans = computed(() => parseProse(this.text()));
}
