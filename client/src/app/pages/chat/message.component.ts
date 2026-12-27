import { DecimalPipe } from '@angular/common';
import { Component, computed, input, output, signal } from '@angular/core';
import type { Message } from '@app/api/models';

@Component({
  selector: 'app-message',
  imports: [DecimalPipe],
  templateUrl: './message.component.html',
})
export class MessageComponent {
  readonly message = input.required<Message>();
  readonly name = input.required<string>();
  readonly position = input.required<number>();
  readonly canSwipe = input.required<boolean>();

  /** Emits the id of the alternate to switch to. */
  readonly swipe = output<number>();
  /** Emits the new text. */
  readonly edit = output<string>();
  readonly branch = output<void>();
  readonly delete = output<void>();

  protected readonly isEditing = signal(false);
  protected readonly alternateIndex = computed(() => this.message().alternates.indexOf(this.message().id));

  protected swipeBy(step: number): void {
    this.swipe.emit(this.message().alternates[this.alternateIndex() + step]);
  }

  protected save(content: string): void {
    this.edit.emit(content);
    this.isEditing.set(false);
  }
}
