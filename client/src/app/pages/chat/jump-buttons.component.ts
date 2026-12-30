import { Component, DestroyRef, inject, output, signal } from '@angular/core';

const SHOWN_MS = 1_200;

const HIDDEN = 'pointer-events-none opacity-0 has-focus-visible:opacity-100';
const CLASSES = {
  shown: 'pointer-events-auto',
  // Stays for as long as the mouse is on it.
  expired: `${HIDDEN} hover:pointer-events-auto hover:opacity-100`,
  hidden: HIDDEN,
};

/** Scrolls to either end of a chat. Hidden until shown for a moment. */
@Component({
  selector: 'app-jump-buttons',
  host: {
    class: 'flex gap-1.5 transition-opacity pointer-coarse:gap-4',
    '[class]': 'classes[state()]',
  },
  template: `
    <button type="button" class="button pointer-coarse:px-4" aria-label="Scroll to start" title="Scroll to start" (click)="toStart.emit()">↑</button>
    <button type="button" class="button pointer-coarse:px-4" aria-label="Scroll to end" title="Scroll to end" (click)="toEnd.emit()">↓</button>
  `,
})
export class JumpButtonsComponent {
  readonly toStart = output<void>();
  readonly toEnd = output<void>();

  protected readonly classes = CLASSES;
  protected readonly state = signal<keyof typeof CLASSES>('hidden');
  private timer = 0;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  show(): void {
    this.state.set('shown');
    clearTimeout(this.timer);
    this.timer = window.setTimeout(() => this.state.set('expired'), SHOWN_MS);
  }

  hide(): void {
    this.state.set('hidden');
    clearTimeout(this.timer);
  }
}
