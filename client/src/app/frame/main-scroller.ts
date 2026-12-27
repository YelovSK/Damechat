import type { ViewportScroller } from '@angular/common';

/** Lets the router remember scroll positions. Its own version scrolls the window, but here only `<main>` scrolls. */
export class MainScroller implements ViewportScroller {
  getScrollPosition(): [number, number] {
    const main = this.main();
    return [main?.scrollLeft ?? 0, main?.scrollTop ?? 0];
  }

  scrollToPosition([left, top]: [number, number]): void {
    this.main()?.scrollTo(left, top);
  }

  // The app has no links to anchors.
  scrollToAnchor(): void {}
  setOffset(): void {}

  setHistoryScrollRestoration(scrollRestoration: 'auto' | 'manual'): void {
    history.scrollRestoration = scrollRestoration;
  }

  private main(): HTMLElement | null {
    return document.querySelector('main');
  }
}
