import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { Branch, BranchHistory, Chat, ImpersonationEvent, Message, OpenedChat } from '@app/api/models';
import { ReplyStream } from '@app/api/reply-stream';
import { from, type Observable, switchMap } from 'rxjs';
import { Alternates } from './alternates';
import { ChatList } from './chat-list';
import { EMPTY_HISTORY, idBefore, join } from './history';

// A press that lasts longer may not have become a click, and by the next one the chat may have changed.
const MAX_PRELOAD_AGE_MS = 1_000;

interface Preload {
  chatId: number;
  branchId: number | null;
  startedAt: number;
  opening: Promise<OpenedChat>;
}

/** The open branch, kept in step with the server. */
@Injectable({ providedIn: 'root' })
export class ChatSession {
  private readonly api = inject(ChatApi);
  private readonly alternates = inject(Alternates);
  private readonly list = inject(ChatList);
  private readonly stream = new ReplyStream(() => {
    this.alternates.forget();
    void this.reload();
  });

  // Counts what was asked for, so that answers overtaken by something newer can be told apart.
  private request = 0;

  /** Done once every swipe so far is saved, or has failed to. */
  private swipes: Promise<unknown> = Promise.resolve();

  private preloaded: Preload | null = null;

  /** The chat on its way. Until it's here, the one before it stays open. */
  private readonly opening = signal<Promise<OpenedChat> | null>(null);
  readonly isOpening = computed(() => this.opening() !== null);

  readonly chat = signal<Chat | null>(null);
  readonly branchId = signal<number | null>(null);

  /** As last saved. */
  readonly history = signal(EMPTY_HISTORY);

  /** The branch's messages, with what is known from following replies filled in. */
  readonly messages = computed<Message[]>(() => {
    const texts = this.stream.texts();
    return this.history().messages.map((message) => {
      const text = texts.get(message.id);
      if (!text) {
        return message;
      }

      const content = message.status === 'generating' ? text.content : message.content;
      return { ...message, content, reasoning: text.reasoning };
    });
  });

  readonly head = computed(() => this.history().messages.at(-1) ?? null);
  readonly isGenerating = computed(() => this.head()?.status === 'generating');

  /** How many tokens the conversation took up in the latest reply that reported it. Null if none did, as in imported chats. */
  readonly contextTokens = computed(() => {
    const generation = this.history().messages.findLast((message) => message.generation?.promptTokens)?.generation;
    return generation ? generation.promptTokens! + (generation.completionTokens ?? 0) : null;
  });

  constructor() {
    // So that swiping the latest reply doesn't have to wait.
    effect(() => {
      const head = this.head();
      if (head && head.alternates.length > 1) {
        void this.alternates.get(head).catch(() => {});
      }
    });
  }

  /** Starts loading a chat that is likely to be opened right after. */
  preload(chatId: number, branchId: number | null): void {
    if (this.chat()?.id === chatId) {
      return;
    }

    const opening = this.api.open(chatId, branchId);
    // It may never be opened, and then nothing else handles this.
    opening.catch(() => {});
    this.preloaded = { chatId, branchId, startedAt: performance.now(), opening };
  }

  forgetPreloaded(): void {
    this.preloaded = null;
  }

  /** Opens a branch, or the one used last when none is given. */
  async open(chatId: number, branchId: number | null): Promise<void> {
    const current = this.chat();
    if (current?.id === chatId) {
      this.opening.set(null);
      this.branchId.set(branchId ?? latestBranch(current).id);
      return this.reload();
    }

    const opening = this.takePreloaded(chatId, branchId) ?? this.api.open(chatId, branchId);
    this.opening.set(opening);
    try {
      const opened = await opening;
      if (this.opening() === opening) {
        this.close();
        this.branchId.set(opened.branchId);
        this.show(opened.chat, opened.history);
      }
    } catch (error) {
      if (this.opening() === opening) {
        this.close();
      }
      throw error;
    }
  }

  close(): void {
    this.request++;
    this.stream.close();
    this.alternates.forget();
    this.opening.set(null);
    this.chat.set(null);
    this.branchId.set(null);
    this.history.set(EMPTY_HISTORY);
  }

  /** Fetches the chat and the messages after the given one. Usually only the last message can have changed. */
  async reload(after = idBefore(this.history(), this.head()?.id)): Promise<void> {
    await this.swipesSaved();
    const chat = this.chat();
    if (chat !== null && this.branchId() !== null) {
      await this.load(this.api.get(chat.id), after);
    }
  }

  async send(content: string, modelProfileIds: number[]): Promise<void> {
    const started = await this.api.send(this.branchId()!, this.head()?.id ?? null, content, modelProfileIds);
    this.stream.follow(started.messageIds);
    await Promise.all([this.reload(), this.list.load()]);
  }

  async reroll(modelProfileIds: number[]): Promise<void> {
    await this.swipesSaved();
    const started = await this.api.reply(this.branchId()!, modelProfileIds);
    this.stream.follow(started.messageIds);
    await this.reload();
  }

  /** Has a model write the user's next message. Unsubscribing stops it. */
  impersonate(directions: string, modelProfileId: number | null): Observable<ImpersonationEvent> {
    const branchId = this.branchId()!;
    return from(this.swipesSaved()).pipe(switchMap(() => this.api.impersonate(branchId, directions, modelProfileId)));
  }

  async stop(): Promise<void> {
    await Promise.all(this.head()!.alternates.map((id) => this.api.stop(id)));
    await this.reload();
  }

  /** Shows an alternate of the latest reply right away, and saves that in the background. */
  async swipe(messageId: number): Promise<void> {
    const head = this.head()!;
    const alternate = (await this.alternates.get(head)).find((message) => message.id === messageId);
    if (!alternate || this.head()?.id !== head.id) {
      return;
    }

    // What is already on its way still has the old one.
    this.request++;
    this.show(this.chat()!, { ...this.history(), messages: [...this.history().messages.slice(0, -1), alternate] });

    const branchId = this.branchId()!;
    const saving = this.swipes.then(async () => {
      const isLatest = this.swipes === swipes;
      if (isLatest) {
        await this.api.swipe(branchId, messageId);
      }
    });
    const swipes = saving.catch(() => {});
    this.swipes = swipes;
    try {
      await saving;
    } finally {
      if (this.swipes === swipes) {
        await this.reload();
      }
    }
  }

  async editMessage(id: number, content: string): Promise<void> {
    await this.api.editMessage(id, content);
    this.alternates.forget();
    this.history.update((history) => ({
      ...history,
      messages: history.messages.map((message) => (message.id === id ? { ...message, content } : message)),
    }));

    // A reload that was already on its way may bring back the old text.
    await this.reload();
  }

  async deleteMessage(id: number): Promise<void> {
    await this.swipesSaved();
    const before = idBefore(this.history(), id);
    await this.api.deleteMessage(this.branchId()!, id);
    await Promise.all([this.reload(before), this.list.load()]);
  }

  async editSummary(id: number, content: string): Promise<void> {
    await this.api.editSummary(id, content);
    await this.reload();
  }

  async deleteSummary(id: number): Promise<void> {
    await this.api.deleteSummary(id);
    await this.reload();
  }

  async setPersona(personaId: number | null): Promise<void> {
    await this.api.setPersona(this.chat()!.id, personaId);
    await this.reload();
  }

  async setPreset(presetId: number | null): Promise<void> {
    await this.api.setPreset(this.chat()!.id, presetId);
    await this.reload();
  }

  private takePreloaded(chatId: number, branchId: number | null): Promise<OpenedChat> | null {
    const preloaded = this.preloaded;
    this.preloaded = null;
    const isUsable =
      preloaded?.chatId === chatId && preloaded.branchId === branchId && performance.now() - preloaded.startedAt < MAX_PRELOAD_AGE_MS;
    return isUsable ? preloaded.opening : null;
  }

  private async swipesSaved(): Promise<void> {
    let swipes;
    do {
      swipes = this.swipes;
      await swipes;
    } while (swipes !== this.swipes);
  }

  private async load(loadingChat: Chat | Promise<Chat>, after: number | null): Promise<void> {
    const request = ++this.request;
    const [chat, history] = await Promise.all([loadingChat, this.api.getHistory(this.branchId()!, after)]);
    if (request !== this.request) {
      return;
    }

    const joined = join(this.history(), history);
    if (joined === null) {
      return this.load(chat, null);
    }

    this.show(chat, joined);
  }

  private show(chat: Chat, history: BranchHistory): void {
    this.chat.set(chat);
    this.history.set(history);
    this.stream.follow(history.messages.filter((message) => message.status === 'generating').map((message) => message.id));
  }
}

function latestBranch(chat: Chat): Branch {
  return chat.branches.reduce((a, b) => (b.updatedAt > a.updatedAt ? b : a));
}
