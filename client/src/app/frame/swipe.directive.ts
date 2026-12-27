import { Directive, ElementRef, inject } from '@angular/core';
import { Layout } from './layout';

const MIN_DISTANCE = 60;
// Slower ones are more likely to select text.
const MAX_DURATION = 500;

/** Moves the drawers by swiping anywhere, because phones use the edges of the screen themselves. */
@Directive()
export class SwipeDirective {
  private readonly layout = inject(Layout);
  private start: { x: number; y: number; time: number } | null = null;

  constructor() {
    // Not bound by Angular, whose listeners make the browser wait for them before it scrolls.
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    element.addEventListener('touchstart', (event) => this.onStart(event), { passive: true });
    element.addEventListener('touchend', (event) => this.onEnd(event), { passive: true });
  }

  private onStart(event: TouchEvent): void {
    const { clientX: x, clientY: y } = event.touches[0];
    const isFree = this.layout.isNarrow() && event.touches.length === 1 && !usesSwipes(event.target as Element);
    this.start = isFree ? { x, y, time: event.timeStamp } : null;
  }

  private onEnd(event: TouchEvent): void {
    if (this.start === null || event.timeStamp - this.start.time > MAX_DURATION) {
      return;
    }

    const x = event.changedTouches[0].clientX - this.start.x;
    const y = event.changedTouches[0].clientY - this.start.y;
    if (Math.abs(x) > MIN_DISTANCE && Math.abs(x) > 2 * Math.abs(y)) {
      this.layout.swipe(x < 0 ? 'left' : 'right');
    }
  }
}

/** Whether something there moves sideways itself: the cursor in a text, or a wide table. */
function usesSwipes(target: Element): boolean {
  for (let element: Element | null = target; element; element = element.parentElement) {
    if (element.matches('input, textarea') || (element.scrollWidth > element.clientWidth && getComputedStyle(element).overflowX === 'auto')) {
      return true;
    }
  }
  return false;
}
