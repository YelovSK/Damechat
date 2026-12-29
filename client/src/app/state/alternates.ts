import { inject, Injectable } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { Message } from '@app/api/models';

/** The other replies to a message, loaded together and kept while the chat is open. */
@Injectable({ providedIn: 'root' })
export class Alternates {
  private readonly api = inject(ChatApi);

  /** By the ids of the alternates, so that a new or deleted one makes them load again. */
  private loaded = new Map<string, Promise<Message[]>>();

  /** All alternates of a message, itself included. */
  get({ id, alternates }: Message): Promise<Message[]> {
    const { loaded } = this;
    const key = alternates.join();
    const known = loaded.get(key);
    if (known) {
      return known;
    }

    const loading = this.api.getAlternates(id);
    loaded.set(key, loading);
    loading.catch(() => loaded.delete(key));
    return loading;
  }

  /** Has to be called when the text of a message changes. */
  forget(): void {
    this.loaded = new Map();
  }
}
