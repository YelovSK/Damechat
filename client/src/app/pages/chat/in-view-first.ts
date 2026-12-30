import { computed, type Signal, signal } from '@angular/core';
import type { Message } from '@app/api/models';
import type { Place } from '@app/state/chat-scroll';

// Enough to fill a screen.
const FIRST_COUNT = 12;
const BATCH_SIZE = 16;

// How many messages from the end, and from where the chat opens, the browser must not skip while they are off-screen.
// Skipped ones only have an estimated height, and there a wrong one would move the text in view.
const EXACT_COUNT = 48;

// How long to add messages for in each frame, in milliseconds.
const SLICE = 16;
// While the user looks at the gap, filling it matters more than smooth scrolling.
const URGENT_SLICE = 50;

interface Elements {
  scroller: HTMLElement;
  /** Stand above and below the messages and take up the space of the missing ones. */
  spacerAbove: HTMLElement;
  spacerBelow: HTMLElement;
}

/**
 * Makes long chats open fast: shows only the messages in view at first, and adds the others over the next frames.
 * What is in view stays where it is meanwhile.
 */
export class InViewFirst {
  // Both count from the end, so that new messages don't move what is shown.
  private readonly shownFrom = signal(FIRST_COUNT);
  private readonly shownTo = signal(0);

  readonly shown = computed(() => this.messages().slice(-this.shownFrom(), this.messages().length - this.shownTo()));
  readonly above = computed(() => this.messages().slice(0, -this.shownFrom()));
  private readonly below = computed(() => this.messages().slice(this.messages().length - this.shownTo()));
  private readonly isMissingAny = computed(() => this.above().length + this.below().length > 0);

  private readonly exactFrom = signal(0);
  private readonly width = signal(0);
  private openedAt = { index: Infinity, offset: 0 };
  private elements: Elements | null = null;
  private frame = 0;

  /** `render` has to bring the page up to date right away. */
  constructor(
    private readonly messages: Signal<Message[]>,
    private readonly render: () => void,
  ) {}

  /** Opens the chat somewhere else than at its end, if that place still exists. Only works before the first render. */
  openAt({ messageId, offset }: Place): boolean {
    const index = this.messages().findIndex((message) => message.id === messageId);
    if (index === -1) {
      return false;
    }

    const fromEnd = this.messages().length - index;
    this.openedAt = { index, offset };
    this.shownFrom.set(Math.max(fromEnd, FIRST_COUNT));
    this.shownTo.set(Math.max(fromEnd - FIRST_COUNT, 0));
    return true;
  }

  start(elements: Elements): void {
    this.exactFrom.set(this.messages().length - EXACT_COUNT);
    this.width.set(elements.spacerAbove.clientWidth);
    this.resizeSpacers(elements);
    this.scrollToOpened(elements.scroller);
    if (!this.isMissingAny()) {
      this.shownFrom.set(Infinity);
      return;
    }

    this.elements = elements;
    // The browser would correct the same movements as `keepInPlace`.
    elements.scroller.style.overflowAnchor = 'none';
    // This frame still belongs to the first messages.
    this.frame = requestAnimationFrame(() => {
      this.frame = requestAnimationFrame(() => this.continue(elements));
    });
  }

  /** How high to assume a message is while the browser skips it. Null if it must not be skipped. */
  skippedHeight(message: Message, index: number): number | null {
    const isExact = index >= this.exactFrom() || Math.abs(index - this.openedAt.index) < EXACT_COUNT;
    return isExact ? null : estimateHeight(message, this.width());
  }

  stop(): void {
    cancelAnimationFrame(this.frame);
    this.elements = null;
  }

  /** Adds everything that is still missing at once. */
  finish(): void {
    if (this.elements) {
      const { scroller } = this.elements;
      this.add(this.elements, () => {
        this.shownFrom.set(Infinity);
        this.shownTo.set(0);
        this.render();
      });
      // Any earlier, and the browser would still react to what was just added.
      requestAnimationFrame(() => (scroller.style.overflowAnchor = ''));
      this.stop();
    }
  }

  /** The first message in view. */
  findPlace(scroller: HTMLElement): Place | null {
    const { top } = scroller.getBoundingClientRect();
    const items = scroller.querySelectorAll('app-message');
    const index = findFirstBelow(top, items);
    return index < items.length ? { messageId: this.shown()[index].id, offset: items[index].getBoundingClientRect().top - top } : null;
  }

  private scrollToOpened(scroller: HTMLElement): void {
    const opened = scroller.querySelectorAll('app-message')[this.openedAt.index - this.above().length];
    if (opened) {
      scroller.scrollTop += opened.getBoundingClientRect().top - scroller.getBoundingClientRect().top - this.openedAt.offset;
    }
  }

  private continue(elements: Elements): void {
    const { scroller, spacerAbove, spacerBelow } = elements;
    const isGapInView =
      scroller.scrollTop < spacerAbove.offsetHeight ||
      (this.below().length > 0 && spacerBelow.getBoundingClientRect().top < scroller.getBoundingClientRect().bottom);
    const end = performance.now() + (isGapInView ? URGENT_SLICE : SLICE);
    this.add(elements, () => {
      do {
        this.shownFrom.update((count) => count + BATCH_SIZE);
        this.shownTo.update((count) => Math.max(count - BATCH_SIZE, 0));
        this.render();
        // Asking for a size makes the browser lay them out now, within the slice.
        scroller.getBoundingClientRect();
      } while (this.isMissingAny() && performance.now() < end);
    });

    if (this.isMissingAny()) {
      this.frame = requestAnimationFrame(() => this.continue(elements));
    } else {
      this.finish();
    }
  }

  private add(elements: Elements, change: () => void): void {
    keepInPlace(elements, () => {
      change();
      this.resizeSpacers(elements);
    });
  }

  private resizeSpacers({ spacerAbove, spacerBelow }: Elements): void {
    const heightOf = (messages: Message[]) => messages.reduce((sum, message) => sum + estimateHeight(message, this.width()), 0);
    spacerAbove.style.height = `${heightOf(this.above())}px`;
    spacerBelow.style.height = `${heightOf(this.below())}px`;
  }
}

/** Close enough for the scrollbar. */
function estimateHeight({ content }: Message, width: number): number {
  const header = 50;
  // A character is about 8.5 pixels wide and 25 high. The rest is what paragraphs leave empty.
  const perCharacter = (8.5 * 25) / width + 0.08;
  return header + content.length * perCharacter;
}

/** The index of the first message that reaches below a height on the screen. */
function findFirstBelow(y: number, messages: NodeListOf<Element>): number {
  let low = 0;
  let high = messages.length;
  while (low < high) {
    const middle = (low + high) >> 1;
    if (messages[middle].getBoundingClientRect().bottom > y) {
      high = middle;
    } else {
      low = middle + 1;
    }
  }
  return low;
}

/** Scrolls by as much as a change moves the messages in view. At the very top, it's the top that stays in view. */
function keepInPlace({ scroller, spacerAbove }: Elements, change: () => void): void {
  const view = scroller.getBoundingClientRect();
  const messages = scroller.querySelectorAll('app-message');
  const anchor = messages[findFirstBelow(view.top, messages)];
  if (!anchor || anchor.getBoundingClientRect().top > view.bottom || scroller.scrollTop === 0) {
    change();
    return;
  }

  const before = anchor.getBoundingClientRect().top;
  const moved = () => anchor.getBoundingClientRect().top - before;
  change();

  // Browsers round scroll positions. Scrolling half a pixel short leaves something for a margin of up to a pixel to make up for.
  spacerAbove.style.marginTop = '1px';
  scroller.scrollTop += moved() - 0.5;
  // At the very top there may be too little left to scroll.
  spacerAbove.style.marginTop = `${Math.min(Math.max(1 - moved(), 0), 1)}px`;
}
