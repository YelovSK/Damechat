import { computed, inject, Injectable, type OnDestroy, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { BranchHistory, Chat, Message } from '@app/api/models';
import { ReplyStream } from '@app/api/reply-stream';

/** The open branch, kept in step with the server. */
@Injectable()
export class ChatSession implements OnDestroy {
  private readonly api = inject(ChatApi);
  private readonly stream = new ReplyStream((messageId) => void this.onReplyFinished(messageId));
  private readonly history = signal<BranchHistory>({ messages: [], summaries: [] });

  readonly chat = signal<Chat | null>(null);
  readonly branchId = signal<number | null>(null);
  readonly branch = computed(() => this.chat()?.branches.find((branch) => branch.id === this.branchId()) ?? null);
  readonly summaries = computed(() => this.history().summaries);

  /** The branch's messages, with the text of replies still being written filled in. */
  readonly messages = computed<Message[]>(() => {
    const texts = this.stream.texts();
    return this.history().messages.map((message) => {
      const text = message.status === 'generating' ? texts.get(message.id) : undefined;
      return text ? { ...message, content: text.content, generation: { ...message.generation!, reasoning: text.reasoning } } : message;
    });
  });

  readonly head = computed(() => this.messages().at(-1) ?? null);
  readonly isGenerating = computed(() => this.head()?.status === 'generating');

  ngOnDestroy(): void {
    this.stream.close();
  }

  /** Opens a branch, or the one used last when none is given. */
  async open(chatId: number, branchId: number | null): Promise<void> {
    if (this.chat()?.id !== chatId) {
      this.stream.close();
      this.chat.set(await this.api.get(chatId));
    }

    const branches = this.chat()!.branches;
    const latest = branches.reduce((a, b) => (b.updatedAt > a.updatedAt ? b : a));
    this.branchId.set(branchId ?? latest.id);
    await this.reload();
  }

  async send(content: string, modelProfileIds: number[]): Promise<void> {
    const started = await this.api.send(this.branchId()!, content, modelProfileIds);
    this.stream.follow(started.messageIds);
    await this.reload();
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
    await this.reload();
  }

  async deleteMessage(id: number): Promise<void> {
    await this.api.deleteMessage(this.branchId()!, id);
    await this.reload();
  }

  async editSummary(id: number, content: string): Promise<void> {
    await this.api.editSummary(id, content);
    await this.reload();
  }

  async deleteSummary(id: number): Promise<void> {
    await this.api.deleteSummary(id);
    await this.reload();
  }

  async reload(): Promise<void> {
    const [chatId, branchId] = [this.chat()!.id, this.branchId()!];
    const [chat, history] = await Promise.all([this.api.get(chatId), this.api.getHistory(branchId)]);

    // Another branch may have been opened in the meantime.
    if (this.chat()?.id !== chatId || this.branchId() !== branchId) {
      return;
    }

    this.chat.set(chat);
    this.history.set(history);
    this.stream.follow(history.messages.filter((message) => message.status === 'generating').map((message) => message.id));
  }

  private async onReplyFinished(messageId: number): Promise<void> {
    if (this.history().messages.some((message) => message.id === messageId)) {
      await this.reload();
    }
  }
}
