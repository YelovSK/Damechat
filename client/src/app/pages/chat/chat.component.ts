import { Component, computed, DestroyRef, effect, inject, input, untracked } from '@angular/core';
import { DetailsDirective } from '@app/frame/details.directive';
import { ChatActions } from '@app/state/chat-actions';
import { ChatDrafts } from '@app/state/chat-drafts';
import { ChatScroll } from '@app/state/chat-scroll';
import { ChatSession } from '@app/state/chat-session';
import { Impersonation } from '@app/state/impersonation';
import { ModelSelection } from '@app/state/model-selection';
import { Dialogs } from '@app/ui/dialogs';
import { ChatViewComponent } from './chat-view.component';
import { ChatDetailsComponent } from './details/chat-details.component';

@Component({
  selector: 'app-chat',
  imports: [ChatDetailsComponent, ChatViewComponent, DetailsDirective],
  templateUrl: './chat.component.html',
})
export class ChatComponent {
  private readonly dialogs = inject(Dialogs);
  private readonly impersonation = inject(Impersonation);
  protected readonly actions = inject(ChatActions);
  protected readonly drafts = inject(ChatDrafts);
  protected readonly models = inject(ModelSelection);
  protected readonly scroll = inject(ChatScroll);
  protected readonly session = inject(ChatSession);

  readonly chatId = input.required<string>();
  readonly branchId = input<string>();

  protected readonly summarizedIds = computed(() => new Set(this.session.history().summaries.map((summary) => summary.messageId)));

  constructor() {
    effect(() => {
      const chatId = Number(this.chatId());
      const branchId = this.branchId() ? Number(this.branchId()) : null;
      untracked(() => void this.session.open(chatId, branchId));
    });

    inject(DestroyRef).onDestroy(() => this.session.close());
  }

  protected async send(content: string): Promise<void> {
    const branchId = this.session.branchId()!;
    await this.session.send(content, this.models.pickedIds());
    this.drafts.set(branchId, '');
    this.impersonation.directions.set('');
  }

  protected async deleteMessage(id: number): Promise<void> {
    if (await this.dialogs.confirm(this.describeDeletion(id), 'Delete')) {
      await this.session.deleteMessage(id);
    }
  }

  private describeDeletion(id: number): string {
    const head = this.session.head()!;
    if (id !== head.id) {
      return 'Delete this message and everything after it?';
    }
    return head.alternates.length > 1 ? 'Delete this alternate? The others stay.' : 'Delete this message?';
  }
}
