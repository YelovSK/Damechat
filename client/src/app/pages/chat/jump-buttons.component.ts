import { Component, DestroyRef, inject, output, signal } from '@angular/core';

const SHOWN_MS = 2_500;

/** Scrolls to either end of a chat. Hidden until shown for a moment. */
@Component({
  selector: 'app-jump-buttons',
  host: {
    class: 'flex gap-1.5 transition-opacity pointer-coarse:gap-4',
    '[class]': "isShown() ? 'pointer-events-auto' : 'pointer-events-none opacity-0 has-focus-visible:opacity-100 hover:pointer-events-auto hover:opacity-100'",
  },
  template: `
    <button type="button" class="button pointer-coarse:px-4" aria-label="Scroll to start" title="Scroll to start" [disabled]="place() === 'start'" (click)="toStart.emit()">↑</button>
    <button type="button" class="button pointer-coarse:px-4" aria-label="Scroll to end" title="Scroll to end" [disabled]="place() === 'end'" (click)="toEnd.emit()">↓</button>
  `,
})
export class JumpButtonsComponent {
  readonly toStart = output<void>();
  readonly toEnd = output<void>();

  /** Which end the chat is at, if any. */
  readonly place = signal<'start' | 'end' | null>(null);

  protected readonly isShown = signal(false);
  private timer = 0;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  show(): void {
    this.isShown.set(true);
    clearTimeout(this.timer);
    this.timer = window.setTimeout(() => this.isShown.set(false), SHOWN_MS);
  }
}
