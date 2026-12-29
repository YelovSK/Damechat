import { signal } from '@angular/core';

const RETRY_DELAY_MS = 3_000;

export interface ReplyText {
  content: string;
  reasoning: string;
}

interface ReplyEvent extends ReplyText {
  messageId: number;
}

/** Follows replies while the server writes them. */
export class ReplyStream {
  private readonly pending = new Set<number>();
  private source: EventSource | null = null;
  private retry: ReturnType<typeof setTimeout> | undefined;

  /** The text of the followed replies so far, by message id. */
  readonly texts = signal<ReadonlyMap<number, ReplyText>>(new Map());

  constructor(private readonly onFinished: (messageId: number) => void) {}

  follow(messageIds: number[]): void {
    const added = messageIds.filter((id) => !this.pending.has(id));
    if (added.length === 0) {
      return;
    }

    added.forEach((id) => this.pending.add(id));
    this.connect();
  }

  close(): void {
    clearTimeout(this.retry);
    this.source?.close();
    this.source = null;
    this.pending.clear();
    this.texts.set(new Map());
  }

  private connect(): void {
    clearTimeout(this.retry);
    this.source?.close();
    const source = new EventSource('/api/replies/stream?' + [...this.pending].map((id) => `id=${id}`).join('&'));
    this.source = source;

    // Every connection, including automatic reconnects, starts over with the full text.
    source.addEventListener('open', () => this.texts.set(new Map()));
    source.addEventListener('text', (event) => this.append(JSON.parse(event.data)));
    source.addEventListener('end', (event) => this.finish(JSON.parse(event.data)));
    source.addEventListener('error', () => {
      // Browsers reconnect by themselves after a lost connection, but give up on an HTTP error.
      if (source.readyState === EventSource.CLOSED) {
        this.retry = setTimeout(() => this.connect(), RETRY_DELAY_MS);
      }
    });
  }

  private append({ messageId, content, reasoning }: ReplyEvent): void {
    this.texts.update((texts) => {
      const text = texts.get(messageId);
      return new Map(texts).set(messageId, {
        content: (text?.content ?? '') + content,
        reasoning: (text?.reasoning ?? '') + reasoning,
      });
    });
  }

  private finish({ messageId }: ReplyEvent): void {
    this.pending.delete(messageId);
    if (this.pending.size === 0) {
      this.source?.close();
      this.source = null;
    }

    this.onFinished(messageId);
  }
}
