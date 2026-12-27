import { Component, computed, input } from '@angular/core';
import { parseProse } from './prose';

@Component({
  selector: 'app-prose',
  host: { class: 'grid gap-2 font-prose text-prose wrap-anywhere' },
  template: `
    @for (paragraph of paragraphs(); track $index) {
      <!-- On one line because the paragraph keeps whitespace. -->
      <p class="min-w-0 whitespace-pre-wrap">@for (span of paragraph; track $index) {<span [class]="span.isDialogue ? 'text-dialogue' : 'text-narration'" [class.italic]="span.isItalic" [class.font-bold]="span.isBold">{{ span.text }}</span>}</p>
    }
  `,
})
export class ProseComponent {
  readonly text = input.required<string>();
  protected readonly paragraphs = computed(() => parseProse(this.text()));
}
