import { Component, computed, DestroyRef, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Message } from '@app/api/models';
import { DetailsDirective } from '@app/frame/details.directive';
import { ChatActions } from '@app/state/chat-actions';
import { ChatSession } from '@app/state/chat-session';
import { ModelSelection } from '@app/state/model-selection';
import { Dialogs } from '@app/ui/dialogs';
import { ChatDetailsComponent } from './details/chat-details.component';
import { MessageComponent } from './message.component';

@Component({
  selector: 'app-chat',
  imports: [ChatDetailsComponent, DetailsDirective, FormsModule, MessageComponent],
  host: { class: '@container flex h-full flex-col' },
  templateUrl: './chat.component.html',
})
export class ChatComponent {
  private readonly dialogs = inject(Dialogs);
  protected readonly actions = inject(ChatActions);
  protected readonly models = inject(ModelSelection);
  protected readonly session = inject(ChatSession);

  readonly chatId = input.required<string>();
  readonly branchId = input<string>();

  /** Stands in for the user in chats without a persona. */
  protected readonly nobody = { name: 'You', thumbnailUrl: null };

  protected readonly draft = signal('');
  protected readonly summarizedIds = computed(() => new Set(this.session.history().summaries.map((summary) => summary.messageId)));

  constructor() {
    effect(() => {
      const chatId = Number(this.chatId());
      const branchId = this.branchId() ? Number(this.branchId()) : null;
      untracked(() => void this.session.open(chatId, branchId));
    });

    void this.models.load();
    inject(DestroyRef).onDestroy(() => this.session.close());
  }

  protected async send(): Promise<void> {
    const content = this.draft().trim();
    if (content && !this.session.isGenerating()) {
      await this.session.send(content, this.models.pickedIds());
      this.draft.set('');
    }
  }

  protected onEnter(event: Event): void {
    if (!(event as KeyboardEvent).shiftKey) {
      event.preventDefault();
      void this.send();
    }
  }

  protected colorOf(message: Message): string | null {
    return message.generation && this.models.colorOf(message.generation.model);
  }

  protected async deleteMessage(id: number): Promise<void> {
    if (await this.dialogs.confirm('Delete this message and everything after it?', 'Delete')) {
      await this.session.deleteMessage(id);
    }
  }
}
