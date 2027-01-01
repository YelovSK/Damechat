import { computed, inject, Injectable, signal, type TemplateRef } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import type { SwipeDirection } from '@app/ui/swipes';
import { filter } from 'rxjs';

type Drawer = 'sidebar' | 'details';

const DETAILS_HIDDEN_KEY = 'details-hidden';

// Has to match Tailwind's "lg", which the templates use.
const NARROW = '(width < 64rem)';

/** What the frame shows around the page. On narrow screens the sides are drawers, of which one can be open. */
@Injectable({ providedIn: 'root' })
export class Layout {
  private readonly narrow = matchMedia(NARROW);
  private readonly drawer = signal<Drawer | null>(null);
  private readonly detailsHidden = signal(localStorage.getItem(DETAILS_HIDDEN_KEY) === 'true');

  readonly isNarrow = signal(this.narrow.matches);

  /** Set by the page through `appDetails`. */
  readonly details = signal<TemplateRef<unknown> | null>(null);

  readonly hasOpenDrawer = computed(() => this.isNarrow() && this.drawer() !== null);
  readonly showsSidebar = computed(() => !this.isNarrow() || this.drawer() === 'sidebar');
  readonly showsDetails = computed(
    () => this.details() !== null && (this.isNarrow() ? this.drawer() === 'details' : !this.detailsHidden()),
  );

  constructor() {
    this.narrow.addEventListener('change', () => this.isNarrow.set(this.narrow.matches));
    inject(Router)
      .events.pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.closeDrawer());
  }

  openDrawer(drawer: Drawer): void {
    this.drawer.set(drawer);
  }

  /** Pulls in the drawer from the side the swipe came from, unless there is one to push back out. */
  swipe(direction: SwipeDirection): void {
    const [pushed, pulled]: Drawer[] = direction === 'left' ? ['sidebar', 'details'] : ['details', 'sidebar'];
    if (this.drawer() === pushed) {
      this.closeDrawer();
    } else if (pulled === 'sidebar' || this.details() !== null) {
      this.openDrawer(pulled);
    }
  }

  closeDrawer(): void {
    this.drawer.set(null);
  }

  toggleDetails(): void {
    this.detailsHidden.update((hidden) => !hidden);
    localStorage.setItem(DETAILS_HIDDEN_KEY, String(this.detailsHidden()));
  }
}
