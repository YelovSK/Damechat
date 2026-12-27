import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { ChatApi } from '@app/api/chat.api';
import type { Branch } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { Toasts } from '@app/ui/toasts';
import { ChatList } from './chat-list';
import { ChatSession } from './chat-session';

interface ChatRef {
  id: number;
  title: string | null;
}

/** What can be done to chats and branches from more than one place. Asks the user where needed. */
@Injectable({ providedIn: 'root' })
export class ChatActions {
  private readonly api = inject(ChatApi);
  private readonly dialogs = inject(Dialogs);
  private readonly list = inject(ChatList);
  private readonly router = inject(Router);
  private readonly session = inject(ChatSession);
  private readonly toasts = inject(Toasts);

  async start(characterId: number): Promise<void> {
    const chat = await this.api.create(characterId);
    await Promise.all([this.list.load(), this.router.navigate(['/chats', chat.id])]);
  }

  async import(characterId: number, files: File[]): Promise<void> {
    const { chats, branches, known } = await this.api.import(characterId, files);
    await this.list.load();
    this.toasts.info(`Imported chats: ${chats}, with branches: ${branches}` + (known > 0 ? `\nAlready here: ${known}` : ''));
  }

  async rename(chat: ChatRef): Promise<void> {
    const title = await this.dialogs.prompt('Chat title', 'Rename', chat.title ?? '');
    if (title) {
      await this.api.rename(chat.id, title);
      await this.refresh();
    }
  }

  async delete(chat: ChatRef): Promise<void> {
    if (await this.dialogs.confirm(`Delete "${chat.title ?? 'New chat'}" with all its branches?`, 'Delete')) {
      if (this.session.chat()?.id === chat.id) {
        await this.router.navigate(['/chats']);
      }

      await this.api.delete(chat.id);
      await this.list.load();
    }
  }

  /** Splits off a new branch from the open one. */
  async branchFrom(messageId: number): Promise<void> {
    const chatId = this.session.chat()!.id;
    const branchId = await this.api.createBranch(chatId, this.session.branchId()!, messageId);
    await Promise.all([this.list.load(), this.router.navigate(['/chats', chatId, branchId])]);
  }

  async renameBranch(branch: Branch): Promise<void> {
    const name = await this.dialogs.prompt('Branch name', 'Rename', branch.name ?? '');
    if (name) {
      await this.api.renameBranch(branch.id, name);
      await this.refresh();
    }
  }

  async deleteBranch(branch: Branch): Promise<void> {
    if (!(await this.dialogs.confirm(`Delete "${branch.name ?? 'New branch'}" and the messages only it has?`, 'Delete'))) {
      return;
    }

    const chat = this.session.chat()!;
    await this.api.deleteBranch(branch.id);
    if (branch.id === this.session.branchId()) {
      const next = chat.branches.find((other) => other.id === branch.parentBranchId) ?? chat.branches.find((other) => other !== branch)!;
      await Promise.all([this.list.load(), this.router.navigate(['/chats', chat.id, next.id])]);
    } else {
      await this.refresh();
    }
  }

  private async refresh(): Promise<void> {
    await Promise.all([this.list.load(), this.session.reload()]);
  }
}
