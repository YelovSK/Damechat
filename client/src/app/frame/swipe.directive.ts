import { Directive, ElementRef, inject } from '@angular/core';
import { listenForSwipes } from '@app/ui/swipes';
import { Layout } from './layout';

/** Moves the drawers by swiping anywhere, because phones use the edges of the screen themselves. */
@Directive()
export class SwipeDirective {
  constructor() {
    const layout = inject(Layout);
    listenForSwipes(
      inject<ElementRef<HTMLElement>>(ElementRef).nativeElement,
      () => layout.isNarrow(),
      (direction) => layout.swipe(direction),
    );
  }
}
