import { afterNextRender, afterRenderEffect, ChangeDetectorRef, Component, computed, DestroyRef, ElementRef, inject, input, model, type OnInit, output, viewChild, viewChildren } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Message, Participant } from '@app/api/models';
import type { Place } from '@app/state/chat-scroll';
import { ActiveModelsComponent } from '@app/ui/active-models.component';
import { InViewFirst } from './in-view-first';
import { JumpButtonsComponent } from './jump-buttons.component';
import { MessageMenuComponent } from './message-menu.component';
import { MessageComponent } from './message.component';

// Everything in which keys already do something.
const HAS_OWN_KEYS = 'input, textarea, select, [role=tab], [role=menu], [role=dialog]';

/** Messages with a box to write the next one, and the keyboard shortcuts for both. */
@Component({
  selector: 'app-chat-view',
  imports: [ActiveModelsComponent, FormsModule, JumpButtonsComponent, MessageComponent, MessageMenuComponent],
  host: {
    class: '@container flex h-full flex-col',
    '(document:keydown)': 'onKey($event)',
    // The browser's search only finds what is on the page.
    '(document:keydown.control.f)': 'list.finish()',
    '(document:keydown.meta.f)': 'list.finish()',
  },
  // Scroll anchoring keeps the text in view in place when a skipped message turns out higher or lower than estimated.
  styles: `
    @supports (overflow-anchor: auto) {
      .skippable {
        content-visibility: auto;
      }
    }

    /* A tap meant for the button that was there before must not hit the one that took its place. */
    @media (width < 40rem) {
      .takes-turns {
        height: 3rem;
        width: 5rem;
        padding: 0;
        animation: ignore-taps 400ms;
      }
    }

    @keyframes ignore-taps {
      from,
      to {
        pointer-events: none;
      }
    }
  `,
  templateUrl: './chat-view.component.html',
})
export class ChatViewComponent implements OnInit {
  private readonly scroller = viewChild.required<ElementRef<HTMLElement>>('scroller');
  private readonly content = viewChild.required<ElementRef<HTMLElement>>('content');
  private readonly spacerAbove = viewChild.required<ElementRef<HTMLElement>>('spacerAbove');
  private readonly spacerBelow = viewChild.required<ElementRef<HTMLElement>>('spacerBelow');
  private readonly draftBox = viewChild<ElementRef<HTMLTextAreaElement>>('draftBox');
  private readonly jumpButtons = viewChild.required(JumpButtonsComponent);
  private readonly messageComponents = viewChildren(MessageComponent);
  private readonly messageElements = viewChildren<MessageComponent, ElementRef<HTMLElement>>(MessageComponent, { read: ElementRef });

  readonly messages = input.required<Message[]>();
  readonly character = input.required<Participant>();
  readonly persona = input.required<Participant | null>();
  readonly summarizedIds = input<ReadonlySet<number>>(new Set());
  /** Messages of a chat that isn't saved yet can only be answered. */
  readonly isSaved = input(true);
  /** Where to open the chat. Null for its end. */
  readonly openAt = input<Place | null>(null);
  readonly draft = model.required<string>();

  /** Emits the message. The draft is left for the parent to clear, once the message has arrived. */
  readonly send = output<string>();
  readonly stop = output<void>();
  readonly reroll = output<void>();
  /** Emits the id of the alternate to switch to. */
  readonly swipe = output<number>();
  readonly edit = output<{ id: number; content: string }>();
  readonly branch = output<number>();
  readonly delete = output<number>();
  /** Emits where the user stopped scrolling. Null for the end. */
  readonly leftAt = output<Place | null>();

  /** Stands in for the user in chats without a persona. */
  protected readonly nobody = { name: 'You', thumbnailUrl: null };

  protected readonly hasText = computed(() => this.draft().trim() !== '');
  protected readonly isGenerating = computed(() => this.messages().at(-1)?.status === 'generating');

  private readonly changes = inject(ChangeDetectorRef);
  protected readonly list = new InViewFirst(this.messages, () => this.changes.detectChanges());

  /** On-screen keyboards have no Shift+Enter, so there Enter makes the new line. */
  protected readonly entersNewLines = matchMedia('(pointer: coarse)').matches;

  protected isAtEnd = true;
  private lastTop = 0;

  constructor() {
    const destroyRef = inject(DestroyRef);

    // In the write phase, which comes before anything measures the messages.
    afterNextRender({
      write: () =>
        this.list.start({
          scroller: this.scroller().nativeElement,
          spacerAbove: this.spacerAbove().nativeElement,
          spacerBelow: this.spacerBelow().nativeElement,
        }),
    });
    destroyRef.onDestroy(() => this.list.stop());

    afterRenderEffect(() => {
      this.messages();
      this.stayAtEnd();
      this.isAtEnd = this.reachesEnd();
    });

    // The message box takes space from the messages as it grows. When only the messages grow, something was unfolded, and the view stays put.
    const observer = new ResizeObserver((entries) => {
      if (entries.some((entry) => entry.target === this.scroller().nativeElement)) {
        this.stayAtEnd();
      }
      this.isAtEnd = this.reachesEnd();
    });
    afterNextRender(async () => {
      observer.observe(this.scroller().nativeElement);

      // Text changes its size when its font arrives.
      await document.fonts.ready;
      this.stayAtEnd();
      observer.observe(this.content().nativeElement);
    });
    destroyRef.onDestroy(() => observer.disconnect());
  }

  ngOnInit(): void {
    const place = this.openAt();
    this.isAtEnd = !place || !this.list.openAt(place);
  }

  /** Only scrolling up leaves the end. The event comes late, so by then the end itself may have moved down. */
  protected onScroll(): void {
    const { scrollTop } = this.scroller().nativeElement;
    this.isAtEnd = this.reachesEnd() || (this.isAtEnd && scrollTop >= this.lastTop);
    this.lastTop = scrollTop;
    if (this.isAtEnd || scrollTop <= 0) {
      this.jumpButtons().hide();
    } else {
      this.jumpButtons().show();
    }
  }

  protected jumpToStart(): void {
    this.list.finish();
    this.scroller().nativeElement.scrollTop = 0;
  }

  protected jumpToEnd(): void {
    this.list.finish();
    this.content().nativeElement.style.minHeight = '';
    const scroller = this.scroller().nativeElement;
    scroller.scrollTop = scroller.scrollHeight;
    this.isAtEnd = true;
  }

  private reachesEnd(): boolean {
    const { scrollTop, scrollHeight, clientHeight } = this.scroller().nativeElement;
    // Both heights are rounded, the position isn't.
    return scrollHeight - clientHeight - scrollTop < 2;
  }

  /** Follows new text while the user is at the end. A new chat is read from the top. */
  private stayAtEnd(): void {
    if (this.isAtEnd && this.isSaved()) {
      const scroller = this.scroller().nativeElement;
      scroller.scrollTop = scroller.scrollHeight;
    }
  }

  /** Another alternate is read from its start, so the view doesn't move to its end. */
  protected onFlip(index: number): void {
    const scroller = this.scroller().nativeElement;
    const message = this.messageElements()[index].nativeElement;
    scroller.scrollTop += Math.min(message.getBoundingClientRect().top - scroller.getBoundingClientRect().top, 0);
    this.isAtEnd = false;

    // A shorter alternate at the end of the chat would otherwise move the buttons away from under the finger.
    this.content().nativeElement.style.minHeight = `${scroller.scrollTop + scroller.clientHeight}px`;
  }

  protected submit(): void {
    const content = this.draft().trim();
    if (content && !this.isGenerating()) {
      this.jumpToEnd();
      this.send.emit(content);
    }
  }

  protected onReroll(): void {
    this.jumpToEnd();
    this.reroll.emit();
  }

  protected onEnter(event: Event): void {
    if (!this.entersNewLines && !(event as KeyboardEvent).shiftKey) {
      event.preventDefault();
      this.submit();
    }
  }

  /** The shortcuts that work anywhere on the page. In the message box, those that would move the cursor need it to be empty. */
  protected onKey(event: KeyboardEvent): void {
    const target = event.target as HTMLElement;
    const draftBox = this.draftBox()?.nativeElement;
    const isInDraft = target === draftBox;
    if (event.defaultPrevented || event.ctrlKey || event.altKey || event.metaKey || event.shiftKey || (!isInDraft && target.closest(HAS_OWN_KEYS))) {
      return;
    }

    const latest = this.messageComponents().at(-1);
    if (event.key === 'Escape' && this.isGenerating()) {
      this.stop.emit();
    } else if (event.key === 'Escape' && isInDraft) {
      draftBox?.blur();
    } else if (event.key === 'Enter' && target === document.body) {
      draftBox?.focus();
    } else if (isInDraft && this.draft()) {
      return;
    } else if (event.key === 'ArrowLeft') {
      latest?.swipeBy(-1);
    } else if (event.key === 'ArrowRight') {
      latest?.swipeBy(1);
    } else if (event.key === 'ArrowUp' && isInDraft && this.isSaved() && !this.isGenerating()) {
      latest?.isEditing.set(true);
    } else {
      return;
    }

    event.preventDefault();
  }
}
