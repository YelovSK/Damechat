import { Component, computed, effect, ElementRef, inject, input, linkedSignal, output, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Message, Participant } from '@app/api/models';
import { Alternates } from '@app/state/alternates';
import { ModelSelection } from '@app/state/model-selection';
import { AvatarComponent, CHARACTER_AVATAR } from '@app/ui/avatar.component';
import { listenForSwipes } from '@app/ui/swipes';
import { ProseComponent } from './prose.component';
import { ReasoningComponent } from './reasoning.component';
import { ReplyStatsComponent } from './reply-stats.component';

@Component({
  selector: 'app-message',
  imports: [AvatarComponent, ProseComponent, ReasoningComponent, ReplyStatsComponent, RouterLink],
  host: { class: 'block' },
  templateUrl: './message.component.html',
})
export class MessageComponent {
  private readonly alternates = inject(Alternates);
  private readonly models = inject(ModelSelection);
  protected readonly avatar = CHARACTER_AVATAR;

  readonly message = input.required<Message>();
  readonly author = input.required<Pick<Participant, 'name' | 'thumbnailUrl'>>();
  /** The author's own page, if there is one. */
  readonly authorLink = input.required<string | null>();
  readonly position = input.required<number>();
  /** Whether the chat can go on from another alternate. If not, the others can still be looked at. */
  readonly canSwipe = input.required<boolean>();
  readonly canChange = input.required<boolean>();

  /** Another alternate is about to be shown, to switch to it or only to look at it. */
  readonly flip = output<void>();
  /** Emits the id of the alternate to switch to. */
  readonly swipe = output<number>();
  /** Emits the new text. */
  readonly edit = output<string>();
  /** Emits the id of the alternate to branch off from. */
  readonly branch = output<number>();
  readonly delete = output<void>();
  /** Emits the button to open it at. */
  readonly openMenu = output<HTMLElement>();

  private readonly editor = viewChild<ElementRef<HTMLTextAreaElement>>('editor');
  // The message is also replaced when only its text or status changed, and that must not reset anything.
  private readonly id = computed(() => this.message().id);
  readonly isEditing = linkedSignal({ source: this.id, computation: () => false });

  protected readonly canSwitch = computed(() => this.message().alternates.length > 1 && !this.isEditing());
  /** Whether the arrows for touch screens are open. They close when editing starts, or when this stops being the latest message. */
  protected readonly isSwitching = linkedSignal({
    source: computed(() => (this.canSwitch() ? this.canSwipe() : null)),
    computation: () => false,
  });

  /** The alternate the user is only looking at. */
  private readonly peeked = linkedSignal<number, Message | null>({ source: this.id, computation: () => null });
  readonly shown = computed(() => (this.canSwipe() ? null : this.peeked()) ?? this.message());
  readonly isPeeking = computed(() => this.shown() !== this.message());
  protected readonly activeAlternateIndex = computed(() => this.message().alternates.indexOf(this.message().id));
  protected readonly alternateIndex = computed(() => this.message().alternates.indexOf(this.shown().id));
  protected readonly color = computed(() => {
    const generation = this.shown().generation;
    return generation && this.models.colorOf(generation.model);
  });

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    listenForSwipes(
      element,
      (touch) => this.canSwitch() && this.canSwipe() && isInMiddleHalf(touch, element),
      (direction) => this.swipeBy(direction === 'left' ? 1 : -1),
    );

    effect((onCleanup) => {
      const editor = this.editor()?.nativeElement;
      if (!editor) {
        return;
      }

      // Focusing would scroll to the end of a long message.
      editor.focus({ preventScroll: true });
      const reveal = () => editor.scrollIntoView({ block: 'nearest' });
      reveal();

      // The keyboard only covers the editor once it has opened.
      visualViewport?.addEventListener('resize', reveal);
      onCleanup(() => visualViewport?.removeEventListener('resize', reveal));
    });
  }

  swipeBy(step: number): void {
    const id = this.message().alternates[this.alternateIndex() + step];
    if (id === undefined || this.isEditing()) {
      return;
    }

    this.flip.emit();
    if (this.canSwipe()) {
      this.swipe.emit(id);
    } else {
      void this.peek(id);
    }
  }

  private async peek(id: number): Promise<void> {
    const alternates = await this.alternates.get(this.message());
    this.peeked.set(alternates.find((message) => message.id === id && id !== this.message().id) ?? null);
  }

  protected stopPeeking(): void {
    this.peeked.set(null);
    this.isSwitching.set(false);
  }

  protected save(content: string): void {
    this.edit.emit(content);
    this.isEditing.set(false);
  }
}

/** The sides are left to the drawers. */
function isInMiddleHalf(touch: Touch, element: HTMLElement): boolean {
  const { left, width } = element.getBoundingClientRect();
  return Math.abs(touch.clientX - left - width / 2) < width / 4;
}
