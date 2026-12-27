import { Component, computed, effect, type ElementRef, input, output, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Message, Participant } from '@app/api/models';
import { AvatarComponent } from '@app/ui/avatar.component';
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
  readonly message = input.required<Message>();
  readonly author = input.required<Pick<Participant, 'name' | 'thumbnailUrl'>>();
  /** The author's own page, if there is one. */
  readonly authorLink = input.required<string | null>();
  readonly position = input.required<number>();
  readonly canSwipe = input.required<boolean>();
  readonly canChange = input.required<boolean>();
  /** The color of the model that wrote it. */
  readonly color = input.required<string | null>();

  /** Emits the id of the alternate to switch to. */
  readonly swipe = output<number>();
  /** Emits the new text. */
  readonly edit = output<string>();
  readonly branch = output<void>();
  readonly delete = output<void>();

  private readonly editor = viewChild<ElementRef<HTMLTextAreaElement>>('editor');
  readonly isEditing = signal(false);
  protected readonly alternateIndex = computed(() => this.message().alternates.indexOf(this.message().id));

  constructor() {
    // Without scrolling, which would jump to the end of a long message.
    effect(() => this.editor()?.nativeElement.focus({ preventScroll: true }));
  }

  swipeBy(step: number): void {
    const id = this.message().alternates[this.alternateIndex() + step];
    if (id !== undefined) {
      this.swipe.emit(id);
    }
  }

  protected save(content: string): void {
    this.edit.emit(content);
    this.isEditing.set(false);
  }
}
