import { DecimalPipe } from '@angular/common';
import { Component, computed, input, output, signal } from '@angular/core';
import type { Message, Participant } from '@app/api/models';
import { AvatarComponent } from '@app/ui/avatar.component';
import { DurationPipe } from '@app/ui/duration.pipe';
import { ProseComponent } from './prose.component';

@Component({
  selector: 'app-message',
  imports: [AvatarComponent, DecimalPipe, DurationPipe, ProseComponent],
  host: { class: 'block' },
  templateUrl: './message.component.html',
})
export class MessageComponent {
  readonly message = input.required<Message>();
  readonly author = input.required<Pick<Participant, 'name' | 'avatarUrl'>>();
  readonly position = input.required<number>();
  readonly canSwipe = input.required<boolean>();
  /** The color of the model that wrote it. */
  readonly color = input.required<string | null>();

  /** Emits the id of the alternate to switch to. */
  readonly swipe = output<number>();
  /** Emits the new text. */
  readonly edit = output<string>();
  readonly branch = output<void>();
  readonly delete = output<void>();

  protected readonly isEditing = signal(false);
  protected readonly alternateIndex = computed(() => this.message().alternates.indexOf(this.message().id));

  /** Over the whole time, because hidden reasoning counts as tokens but comes before the first visible one. */
  protected readonly tokensPerSecond = computed(() => {
    const generation = this.message().generation;
    return generation?.completionTokens && generation.totalMs ? (generation.completionTokens * 1000) / generation.totalMs : null;
  });

  protected swipeBy(step: number): void {
    this.swipe.emit(this.message().alternates[this.alternateIndex() + step]);
  }

  protected save(content: string): void {
    this.edit.emit(content);
    this.isEditing.set(false);
  }
}
