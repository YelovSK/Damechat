import { computed, type Signal, signal } from '@angular/core';
import type { Message } from '@app/api/models';

// Enough to fill a screen.
const FIRST_COUNT = 12;
const BATCH_SIZE = 8;

// How long to add messages for in each frame, in milliseconds.
const SLICE = 16;
// While the user looks at the gap, filling it matters more than smooth scrolling.
const URGENT_SLICE = 50;

interface Elements {
  scroller: HTMLElement;
  /** Stands above the messages and takes up the space of the missing ones. */
  spacer: HTMLElement;
}

/**
 * Makes long chats open fast: shows only the last messages at first, and adds the earlier ones over the next frames.
 * What is in view stays where it is meanwhile.
 */
export class TailFirst {
  private readonly count = signal(FIRST_COUNT);
  readonly shown = computed(() => this.messages().slice(-this.count()));
  readonly missing = computed(() => this.messages().slice(0, -this.count()));

  private elements: Elements | null = null;
  private frame = 0;

  /** `render` has to bring the page up to date right away. */
  constructor(
    private readonly messages: Signal<Message[]>,
    private readonly render: () => void,
  ) {}

  start(elements: Elements): void {
    if (this.missing().length === 0) {
      this.count.set(Infinity);
      return;
    }

    this.elements = elements;
    // The browser would correct the same movements as `keepInPlace`.
    elements.scroller.style.overflowAnchor = 'none';
    this.resizeSpacer(elements);
    // This frame still belongs to the last messages.
    this.frame = requestAnimationFrame(() => {
      this.frame = requestAnimationFrame(() => this.continue(elements));
    });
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
        this.count.set(Infinity);
        this.render();
      });
      // Any earlier, and the browser would still react to what was just added.
      requestAnimationFrame(() => (scroller.style.overflowAnchor = ''));
      this.stop();
    }
  }

  private continue(elements: Elements): void {
    const { scroller, spacer } = elements;
    const isGapInView = scroller.scrollTop < spacer.offsetHeight;
    const end = performance.now() + (isGapInView ? URGENT_SLICE : SLICE);
    this.add(elements, () => {
      do {
        this.count.update((count) => count + BATCH_SIZE);
        this.render();
        // Asking for a size makes the browser lay them out now, within the slice.
        scroller.getBoundingClientRect();
      } while (this.missing().length > 0 && performance.now() < end);
    });

    if (this.missing().length > 0) {
      this.frame = requestAnimationFrame(() => this.continue(elements));
    } else {
      this.finish();
    }
  }

  private add(elements: Elements, change: () => void): void {
    keepInPlace(elements, () => {
      change();
      this.resizeSpacer(elements);
    });
  }

  private resizeSpacer({ spacer }: Elements): void {
    const width = spacer.clientWidth;
    const height = this.missing().reduce((sum, message) => sum + estimateHeight(message, width), 0);
    spacer.style.height = `${height}px`;
  }
}

/** Close enough for the scrollbar. */
function estimateHeight({ content }: Message, width: number): number {
  const header = 50;
  // A character is about 8.5 pixels wide and 25 high. The rest is what paragraphs leave empty.
  const perCharacter = (8.5 * 25) / width + 0.08;
  return header + content.length * perCharacter;
}

/** Scrolls by as much as a change moves the messages in view. At the very top, it's the top that stays in view. */
function keepInPlace({ scroller, spacer }: Elements, change: () => void): void {
  const view = scroller.getBoundingClientRect();
  const anchor = [...scroller.querySelectorAll('app-message')].find((message) => message.getBoundingClientRect().bottom > view.top);
  if (!anchor || anchor.getBoundingClientRect().top > view.bottom || scroller.scrollTop === 0) {
    change();
    return;
  }

  const before = anchor.getBoundingClientRect().top;
  const moved = () => anchor.getBoundingClientRect().top - before;
  change();

  // Browsers round scroll positions. Scrolling half a pixel short leaves something for a margin of up to a pixel to make up for.
  spacer.style.marginTop = '1px';
  scroller.scrollTop += moved() - 0.5;
  // At the very top there may be too little left to scroll.
  spacer.style.marginTop = `${Math.min(Math.max(1 - moved(), 0), 1)}px`;
}
