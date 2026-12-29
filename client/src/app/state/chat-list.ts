import { computed, inject, Injectable, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { ChatListItem } from '@app/api/models';

const STORAGE_KEY = 'chat-list';
// The address of the bundle, whose name changes with the code. Other code may expect chats to look different.
const BUILD = import.meta.url;

interface SavedList {
  build: string;
  chats: ChatListItem[];
}

@Injectable({ providedIn: 'root' })
export class ChatList {
  private readonly api = inject(ChatApi);

  /** Starts with the list from last time, so that there is something to show until the current one is here. */
  readonly chats = signal(readSaved());
  readonly isLoaded = signal(false);

  /** The chats of each character, both starting with the most recently used. */
  readonly byCharacter = computed(() => [...Map.groupBy(this.chats(), (chat) => chat.character.id).values()]);

  async load(): Promise<void> {
    const chats = await this.api.list();
    this.chats.set(chats);
    this.isLoaded.set(true);
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ build: BUILD, chats } satisfies SavedList));
  }

  /** Removes what is saved on this device. Has to happen when logging out, because it contains parts of messages. */
  forget(): void {
    localStorage.removeItem(STORAGE_KEY);
  }
}

function readSaved(): ChatListItem[] {
  const saved: SavedList | null = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null');
  return saved?.build === BUILD ? saved.chats : [];
}
