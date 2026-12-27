import { Component, inject, input, linkedSignal, resource } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';

/** What a model thought before replying. Folded, and only loaded once unfolded. */
@Component({
  selector: 'app-reasoning',
  host: { class: 'block text-xs text-dim' },
  template: `
    <details [open]="isOpen() && !loaded.isLoading()">
      <summary class="hover:text-bright pointer-coarse:-my-1 pointer-coarse:py-2" (click)="toggle($event)">reasoning</summary>
      <div class="mt-1 border-l border-line pl-3 wrap-anywhere whitespace-pre-wrap">
        @if (known(); as text) {{{ text }}} @else if (loaded.hasValue()) {{{ loaded.value() }}} @else if (loaded.error()) {<span class="text-error">Couldn't load it.</span>}
      </div>
    </details>
  `,
})
export class ReasoningComponent {
  private readonly api = inject(ChatApi);

  readonly messageId = input.required<number>();
  /** The text, if it doesn't need to be loaded. */
  readonly known = input<string>();

  protected readonly isOpen = linkedSignal({ source: this.messageId, computation: () => false });
  protected readonly loaded = resource({
    params: () => (this.isOpen() && !this.known() ? this.messageId() : undefined),
    loader: ({ params: messageId }) => this.api.getReasoning(messageId),
  });

  protected toggle(event: Event): void {
    // It would unfold right away, still empty.
    event.preventDefault();
    this.isOpen.update((isOpen) => !isOpen);
  }
}
