import { Component, inject, input, resource, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';

/** What a model thought before replying. Folded, and only loaded once unfolded. */
@Component({
  selector: 'app-reasoning',
  host: { class: 'block text-xs text-dim' },
  template: `
    <details (toggle)="wasOpened.set(true)">
      <summary class="hover:text-bright">reasoning</summary>
      <div class="mt-1 border-l border-line pl-3 wrap-anywhere whitespace-pre-wrap">
        @if (known(); as text) {{{ text }}} @else if (loaded.hasValue()) {{{ loaded.value() }}} @else if (loaded.error()) {<span class="text-error">Couldn't load it.</span>} @else {loading…}
      </div>
    </details>
  `,
})
export class ReasoningComponent {
  private readonly api = inject(ChatApi);

  readonly messageId = input.required<number>();
  /** The text, if it doesn't need to be loaded. */
  readonly known = input<string>();

  protected readonly wasOpened = signal(false);
  protected readonly loaded = resource({
    params: () => (this.wasOpened() && !this.known() ? this.messageId() : undefined),
    loader: ({ params: messageId }) => this.api.getReasoning(messageId),
  });
}
