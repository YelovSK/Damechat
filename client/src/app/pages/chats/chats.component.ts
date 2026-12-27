import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChatApi } from '@app/api/chat.api';
import type { ChatListItem } from '@app/api/models';

@Component({
  selector: 'app-chats',
  imports: [DatePipe, RouterLink],
  templateUrl: './chats.component.html',
})
export class ChatsComponent {
  private readonly api = inject(ChatApi);
  private readonly chats = signal<ChatListItem[]>([]);

  protected readonly characters = computed(() => [...Map.groupBy(this.chats(), (chat) => chat.characterId).values()]);

  constructor() {
    void this.load();
  }

  protected async delete(chat: ChatListItem): Promise<void> {
    if (confirm(`Delete "${chat.title ?? 'New chat'}" with all its branches?`)) {
      await this.api.delete(chat.id);
      await this.load();
    }
  }

  private async load(): Promise<void> {
    this.chats.set(await this.api.list());
  }
}
