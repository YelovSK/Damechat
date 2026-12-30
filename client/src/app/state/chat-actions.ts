import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { ChatApi } from '@app/api/chat.api';
import type { ChatListItem, StartChatInput } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { ChatList } from './chat-list';
import { ChatSession } from './chat-session';

interface ChatRef {
  id: number;
  title: string | null;
}

interface BranchRef {
  id: number;
  name: string | null;
  parentBranchId: number | null;
}

interface ChatWithBranches {
  id: number;
  branches: readonly BranchRef[];
}

/** What can be done to chats and branches from more than one place. Asks the user where needed. */
@Injectable({ providedIn: 'root' })
export class ChatActions {
  private readonly api = inject(ChatApi);
  private readonly dialogs = inject(Dialogs);
  private readonly list = inject(ChatList);
  private readonly router = inject(Router);
  private readonly session = inject(ChatSession);

  /** Creates a chat and opens it in place of the page it was started from. */
  async start(input: StartChatInput): Promise<void> {
    const id = await this.api.start(input);
    await Promise.all([this.list.load(), this.router.navigate(['/chats', id], { replaceUrl: true })]);
  }

  async rename(chat: ChatRef): Promise<void> {
    const title = await this.dialogs.prompt('Chat title', 'Rename', chat.title ?? '');
    if (title) {
      await this.api.rename(chat.id, title);
      await this.refresh();
    }
  }

  async delete(chat: ChatListItem): Promise<void> {
    const branches = chat.branches.length > 1 ? ' with all its branches' : '';
    if (await this.dialogs.confirm(`Delete "${chat.title ?? 'New chat'}"${branches}?`, 'Delete')) {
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

  async renameBranch(branch: BranchRef): Promise<void> {
    const name = await this.dialogs.prompt('Branch name', 'Rename', branch.name ?? '');
    if (name) {
      await this.api.renameBranch(branch.id, name);
      await this.refresh();
    }
  }

  async deleteBranch(chat: ChatWithBranches, branch: BranchRef): Promise<void> {
    if (!(await this.dialogs.confirm(`Delete "${branch.name ?? 'New branch'}" and the messages only it has?`, 'Delete'))) {
      return;
    }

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
