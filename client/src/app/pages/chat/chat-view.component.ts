import { Component, computed, type ElementRef, inject, input, model, output, viewChild, viewChildren } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Message, Participant } from '@app/api/models';
import { ModelSelection } from '@app/state/model-selection';
import { MessageComponent } from './message.component';

// Everything in which keys already do something.
const HAS_OWN_KEYS = 'input, textarea, select, [role=tab], [role=menu], [role=dialog]';

/** Messages with a box to write the next one, and the keyboard shortcuts for both. */
@Component({
  selector: 'app-chat-view',
  imports: [FormsModule, MessageComponent],
  host: { class: '@container flex h-full flex-col', '(document:keydown)': 'onKey($event)' },
  templateUrl: './chat-view.component.html',
})
export class ChatViewComponent {
  protected readonly models = inject(ModelSelection);
  private readonly scroller = viewChild.required<ElementRef<HTMLElement>>('scroller');
  private readonly draftBox = viewChild<ElementRef<HTMLTextAreaElement>>('draftBox');
  private readonly messageComponents = viewChildren(MessageComponent);

  readonly messages = input.required<Message[]>();
  readonly character = input.required<Participant>();
  readonly persona = input.required<Participant | null>();
  readonly summarizedIds = input<ReadonlySet<number>>(new Set());
  /** Messages of a chat that isn't saved yet can only be answered. */
  readonly isSaved = input(true);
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

  /** Stands in for the user in chats without a persona. */
  protected readonly nobody = { name: 'You', thumbnailUrl: null };

  protected readonly isGenerating = computed(() => this.messages().at(-1)?.status === 'generating');

  constructor() {
    void this.models.load();
  }

  protected onSwipe(id: number): void {
    if (!this.isSaved()) {
      this.scroller().nativeElement.scrollTop = 0;
    }
    this.swipe.emit(id);
  }

  protected submit(): void {
    const content = this.draft().trim();
    if (content && !this.isGenerating()) {
      this.send.emit(content);
    }
  }

  protected onEnter(event: Event): void {
    if (!(event as KeyboardEvent).shiftKey) {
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

  protected colorOf(message: Message): string | null {
    return message.generation && this.models.colorOf(message.generation.model);
  }
}
