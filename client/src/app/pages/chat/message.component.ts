import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, effect, type ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Message, Participant } from '@app/api/models';
import { Alternates } from '@app/state/alternates';
import { ModelSelection } from '@app/state/model-selection';
import { AvatarComponent } from '@app/ui/avatar.component';
import { ProseComponent } from './prose.component';
import { ReasoningComponent } from './reasoning.component';
import { ReplyStatsComponent } from './reply-stats.component';

@Component({
  selector: 'app-message',
  imports: [AvatarComponent, NgTemplateOutlet, ProseComponent, ReasoningComponent, ReplyStatsComponent, RouterLink],
  host: { class: 'block' },
  templateUrl: './message.component.html',
})
export class MessageComponent {
  private readonly alternates = inject(Alternates);
  private readonly models = inject(ModelSelection);

  readonly message = input.required<Message>();
  readonly author = input.required<Pick<Participant, 'name' | 'thumbnailUrl'>>();
  /** The author's own page, if there is one. */
  readonly authorLink = input.required<string | null>();
  readonly position = input.required<number>();
  /** Whether the chat can go on from another alternate. If not, the others can still be looked at. */
  readonly canSwipe = input.required<boolean>();
  readonly canChange = input.required<boolean>();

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
  readonly isEditing = signal(false);

  /** The alternate the user is only looking at. */
  private readonly peeked = signal<Message | null>(null);
  readonly shown = computed(() => (this.canSwipe() ? null : this.peeked()) ?? this.message());
  readonly isPeeking = computed(() => this.shown() !== this.message());
  protected readonly activeAlternateIndex = computed(() => this.message().alternates.indexOf(this.message().id));
  protected readonly alternateIndex = computed(() => this.message().alternates.indexOf(this.shown().id));
  protected readonly color = computed(() => {
    const generation = this.shown().generation;
    return generation && this.models.colorOf(generation.model);
  });

  constructor() {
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
  }

  protected save(content: string): void {
    this.edit.emit(content);
    this.isEditing.set(false);
  }
}
