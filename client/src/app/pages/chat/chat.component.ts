import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ChatApi } from '@app/api/chat.api';
import { LibraryApi } from '@app/api/library.api';
import type { Persona, Prompt, Summary } from '@app/api/models';
import { BranchTreeComponent } from './branch-tree.component';
import { ChatSession } from './chat-session';
import { MessageComponent } from './message.component';
import { ModelPickerComponent } from './model-picker.component';

@Component({
  selector: 'app-chat',
  imports: [BranchTreeComponent, FormsModule, MessageComponent, ModelPickerComponent, RouterLink],
  providers: [ChatSession],
  templateUrl: './chat.component.html',
  styleUrl: './chat.component.css',
})
export class ChatComponent {
  private readonly api = inject(ChatApi);
  private readonly library = inject(LibraryApi);
  private readonly router = inject(Router);
  protected readonly session = inject(ChatSession);

  readonly chatId = input.required<string>();
  readonly branchId = input<string>();

  protected readonly draft = signal('');
  protected readonly modelProfileIds = signal<number[]>([]);
  protected readonly personas = signal<Persona[]>([]);
  protected readonly prompt = signal<Prompt | null>(null);
  protected readonly summaryByMessage = computed(() => new Map(this.session.summaries().map((summary) => [summary.messageId, summary])));

  constructor() {
    effect(() => {
      const chatId = Number(this.chatId());
      const branchId = this.branchId() ? Number(this.branchId()) : null;
      untracked(() => {
        this.prompt.set(null);
        void this.session.open(chatId, branchId);
      });
    });

    void this.library.personas.list().then((personas) => this.personas.set(personas));
  }

  protected async send(): Promise<void> {
    const content = this.draft().trim();
    if (content && !this.session.isGenerating()) {
      await this.session.send(content, this.modelProfileIds());
      this.draft.set('');
    }
  }

  protected onEnter(event: Event): void {
    if (!(event as KeyboardEvent).shiftKey) {
      event.preventDefault();
      void this.send();
    }
  }

  protected async rename(): Promise<void> {
    const chat = this.session.chat()!;
    const title = prompt('Chat title', chat.title ?? '');
    if (title) {
      await this.api.update(chat.id, title, chat.personaId);
      await this.session.reload();
    }
  }

  protected async setPersona(personaId: number | null): Promise<void> {
    const chat = this.session.chat()!;
    await this.api.update(chat.id, chat.title ?? 'New chat', personaId);
    await this.session.reload();
  }

  protected async branchFrom(messageId: number): Promise<void> {
    const chatId = this.session.chat()!.id;
    const branchId = await this.api.createBranch(chatId, this.session.branchId()!, messageId);
    await this.router.navigate(['/chats', chatId, branchId]);
  }

  protected async renameBranch(id: number, currentName: string | null): Promise<void> {
    const name = prompt('Branch name', currentName ?? '');
    if (name) {
      await this.api.renameBranch(id, name);
      await this.session.reload();
    }
  }

  protected async deleteBranch(id: number): Promise<void> {
    if (!confirm('Delete this branch and the messages only it has?')) {
      return;
    }

    await this.api.deleteBranch(id);
    if (id === this.session.branchId()) {
      const next = this.session.chat()!.branches.find((branch) => branch.id !== id)!;
      await this.router.navigate(['/chats', this.session.chat()!.id, next.id]);
    } else {
      await this.session.reload();
    }
  }

  protected async deleteMessage(id: number): Promise<void> {
    if (confirm('Delete this message and everything after it?')) {
      await this.session.deleteMessage(id);
    }
  }

  protected async editSummary(summary: Summary, content: string): Promise<void> {
    await this.session.editSummary(summary.id, content);
  }

  protected async togglePrompt(): Promise<void> {
    this.prompt.set(this.prompt() ? null : await this.api.previewPrompt(this.session.branchId()!, this.modelProfileIds()[0] ?? null));
  }
}
