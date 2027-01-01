const MIN_DISTANCE = 60;
// Slower ones are more likely to select text.
const MAX_DURATION = 500;

export type SwipeDirection = 'left' | 'right';

/** Listens for swipes that start where `accepts` allows it. Elements around this one don't see those. */
export function listenForSwipes(
  element: HTMLElement,
  accepts: (touch: Touch) => boolean,
  onSwipe: (direction: SwipeDirection) => void,
): void {
  let start: { x: number; y: number; time: number } | null = null;

  // Not bound by Angular, whose listeners make the browser wait for them before it scrolls.
  element.addEventListener(
    'touchstart',
    (event) => {
      const touch = event.touches[0];
      start = null;
      if (event.touches.length === 1 && accepts(touch) && !usesSwipes(event.target as Element)) {
        start = { x: touch.clientX, y: touch.clientY, time: event.timeStamp };
        event.stopPropagation();
      }
    },
    { passive: true },
  );

  element.addEventListener(
    'touchend',
    (event) => {
      const from = start;
      start = null;
      if (from === null) {
        return;
      }

      event.stopPropagation();
      if (event.timeStamp - from.time > MAX_DURATION) {
        return;
      }

      const x = event.changedTouches[0].clientX - from.x;
      const y = event.changedTouches[0].clientY - from.y;
      if (Math.abs(x) > MIN_DISTANCE && Math.abs(x) > 2 * Math.abs(y)) {
        onSwipe(x < 0 ? 'left' : 'right');
      }
    },
    { passive: true },
  );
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
