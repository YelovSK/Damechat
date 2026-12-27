import { computed, inject, Injectable, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { ChatListItem } from '@app/api/models';

@Injectable({ providedIn: 'root' })
export class ChatList {
  private readonly api = inject(ChatApi);

  readonly chats = signal<ChatListItem[]>([]);
  readonly isLoaded = signal(false);

  /** The chats of each character, both starting with the most recently used. */
  readonly byCharacter = computed(() => [...Map.groupBy(this.chats(), (chat) => chat.character.id).values()]);

  async load(): Promise<void> {
    this.chats.set(await this.api.list());
    this.isLoaded.set(true);
  }
}
