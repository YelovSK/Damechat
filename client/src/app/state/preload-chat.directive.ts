import { Directive, inject, input } from '@angular/core';
import { ChatSession } from './chat-session';

/** Starts loading the chat a link leads to when it's pressed, without waiting for the click. */
@Directive({
  selector: 'a[appPreloadChat]',
  host: {
    '(pointerdown)': 'onDown($event)',
    // The press turned out to be the start of scrolling.
    '(pointercancel)': 'session.forgetPreloaded()',
  },
})
export class PreloadChatDirective {
  protected readonly session = inject(ChatSession);

  readonly chatId = input.required<number>({ alias: 'appPreloadChat' });
  readonly branchId = input<number | null>(null, { alias: 'appPreloadBranch' });

  protected onDown(event: PointerEvent): void {
    if (event.button === 0) {
      this.session.preload(this.chatId(), this.branchId());
    }
  }
}
