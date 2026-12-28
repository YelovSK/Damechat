import { computed, inject, Injectable, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { Branch, BranchHistory, Chat, Message } from '@app/api/models';
import { ReplyStream } from '@app/api/reply-stream';
import { ChatList } from './chat-list';
import { EMPTY_HISTORY, idBefore, join } from './history';

interface OpenedChat {
  chat: Chat;
  branchId: number;
  history: BranchHistory;
}

/** The open branch, kept in step with the server. */
@Injectable({ providedIn: 'root' })
export class ChatSession {
  private readonly api = inject(ChatApi);
  private readonly list = inject(ChatList);
  private readonly stream = new ReplyStream(() => void this.reload());

  // Counts what was asked for, so that answers overtaken by something newer can be told apart.
  private request = 0;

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

  /** How many tokens the conversation took up in the latest reply that reported it. */
  readonly contextTokens = computed(() => {
    const generation = this.history().messages.findLast((message) => message.generation?.promptTokens)?.generation;
    return generation ? generation.promptTokens! + (generation.completionTokens ?? 0) : 0;
  });

  /** Opens a branch, or the one used last when none is given. */
  async open(chatId: number, branchId: number | null): Promise<void> {
    const current = this.chat();
    if (current?.id === chatId) {
      this.opening.set(null);
      this.branchId.set(branchId ?? latestBranch(current).id);
      return this.reload();
    }

    const opening = this.fetch(chatId, branchId);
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
    this.opening.set(null);
    this.chat.set(null);
    this.branchId.set(null);
    this.history.set(EMPTY_HISTORY);
  }

  /** Fetches the chat and the messages after the given one. Usually only the last message can have changed. */
  async reload(after = idBefore(this.history(), this.head()?.id)): Promise<void> {
    const chat = this.chat();
    if (chat !== null && this.branchId() !== null) {
      await this.load(this.api.get(chat.id), after);
    }
  }

  async send(content: string, modelProfileIds: number[]): Promise<void> {
    const started = await this.api.send(this.branchId()!, content, modelProfileIds);
    this.stream.follow(started.messageIds);
    await Promise.all([this.reload(), this.list.load()]);
  }

  async reroll(modelProfileIds: number[]): Promise<void> {
    const started = await this.api.reply(this.branchId()!, modelProfileIds);
    this.stream.follow(started.messageIds);
    await this.reload();
  }

  async stop(): Promise<void> {
    await Promise.all(this.head()!.alternates.map((id) => this.api.stop(id)));
    await this.reload();
  }

  async swipe(messageId: number): Promise<void> {
    await this.api.swipe(this.branchId()!, messageId);
    await this.reload();
  }

  async editMessage(id: number, content: string): Promise<void> {
    await this.api.editMessage(id, content);
    this.history.update((history) => ({
      ...history,
      messages: history.messages.map((message) => (message.id === id ? { ...message, content } : message)),
    }));

    // A reload that was already on its way may bring back the old text.
    await this.reload();
  }

  async deleteMessage(id: number): Promise<void> {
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

  private async fetch(chatId: number, branchId: number | null): Promise<OpenedChat> {
    const chat = await this.api.get(chatId);
    const id = branchId ?? latestBranch(chat).id;
    return { chat, branchId: id, history: await this.api.getHistory(id, null) };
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
