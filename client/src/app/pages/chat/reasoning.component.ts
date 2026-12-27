import { CdkScrollable } from '@angular/cdk/scrolling';
import { afterRenderEffect, Component, type ElementRef, inject, input, resource, signal, viewChild } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';

/** What a model thought before replying. Folded, and only loaded once unfolded. */
@Component({
  selector: 'app-reasoning',
  host: { class: 'block text-xs text-dim' },
  template: `
    <details #details>
      <summary class="hover:text-bright" (click)="toggle($event)">reasoning{{ loaded.isLoading() ? '…' : '' }}</summary>
      <div class="mt-1 border-l border-line pl-3 wrap-anywhere whitespace-pre-wrap">
        @if (known(); as text) {{{ text }}} @else if (loaded.hasValue()) {{{ loaded.value() }}} @else if (loaded.error()) {<span class="text-error">Couldn't load it.</span>}
      </div>
    </details>
  `,
})
export class ReasoningComponent {
  private readonly api = inject(ChatApi);
  private readonly scroller = inject(CdkScrollable).getElementRef().nativeElement;
  private readonly details = viewChild.required<ElementRef<HTMLDetailsElement>>('details');

  readonly messageId = input.required<number>();
  /** The text, if it doesn't need to be loaded. */
  readonly known = input<string>();

  private readonly isOpen = signal(false);
  private readonly wasOpened = signal(false);
  protected readonly loaded = resource({
    params: () => (this.wasOpened() && !this.known() ? this.messageId() : undefined),
    loader: ({ params: messageId }) => this.api.getReasoning(messageId),
  });

  constructor() {
    afterRenderEffect(() => this.unfold(this.isOpen() && !this.loaded.isLoading()));
  }

  protected toggle(event: Event): void {
    event.preventDefault();
    this.isOpen.update((isOpen) => !isOpen);
    this.wasOpened.set(true);
  }

  /** The chat is scrolled from the bottom, so left alone, everything above the text would move instead of what is below it. */
  private unfold(open: boolean): void {
    const details = this.details().nativeElement;
    if (details.open !== open) {
      const top = details.getBoundingClientRect().top;
      details.open = open;
      this.scroller.scrollBy(0, details.getBoundingClientRect().top - top);
    }
  }
}
