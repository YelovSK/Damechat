import { Component, inject, output, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import { ChatList } from '@app/state/chat-list';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { readFolder } from './silly-tavern-folder';

interface Progress {
  name: string;
  done: number;
  total: number;
}

interface Outcome {
  characters: number;
  chats: number;
  problems: string[];
}

/** Moves characters and their chats over from SillyTavern, one character at a time so that one bad file can't sink the rest. */
@Component({
  selector: 'app-silly-tavern-import',
  imports: [FileButtonComponent],
  host: { class: 'contents' },
  template: `
    @if (progress(); as progress) {
      <span class="self-center text-live" role="status">{{ progress.done + 1 }}/{{ progress.total }} {{ progress.name }}</span>
    } @else {
      <app-file-button
        label="Import from SillyTavern"
        look="button"
        title="Pick the folder data/default-user in SillyTavern. Only characters and chats are read."
        [folder]="true"
        (picked)="import($event)"
      />
    }

    @if (outcome(); as outcome) {
      <div class="order-last flex basis-full items-start gap-3 border border-line-strong bg-raised px-3 py-2">
        <div class="min-w-0 flex-1 wrap-anywhere" role="status">
          New characters: {{ outcome.characters }}, new chats: {{ outcome.chats }}
          @if (outcome.problems.length > 0) {
            <ul class="mt-1 text-error">
              @for (problem of outcome.problems; track $index) {
                <li>{{ problem }}</li>
              }
            </ul>
          }
        </div>
        <button type="button" class="action" (click)="this.outcome.set(null)">dismiss</button>
      </div>
    }
  `,
})
export class SillyTavernImportComponent {
  private readonly api = inject(LibraryApi);
  private readonly chats = inject(ChatList);

  readonly finished = output<void>();

  protected readonly progress = signal<Progress | null>(null);
  protected readonly outcome = signal<Outcome | null>(null);

  protected async import(files: File[]): Promise<void> {
    const { characters, orphans } = readFolder(files);
    const outcome: Outcome = { characters: 0, chats: 0, problems: orphans.map((name) => `${name}: has chats but no character card`) };
    if (characters.length === 0) {
      outcome.problems.push('There are no characters in this folder. Pick data/default-user in SillyTavern.');
    }

    this.outcome.set(null);
    for (const [done, { card, chats }] of characters.entries()) {
      this.progress.set({ name: card.name, done, total: characters.length });
      try {
        const summary = await this.api.importFromSillyTavern(card, chats);
        outcome.characters += summary.isNewCharacter ? 1 : 0;
        outcome.chats += summary.chats;
        outcome.problems.push(...summary.unreadableChats.map((name) => `${name}: not a readable chat`));
      } catch {
        outcome.problems.push(`${card.name}: failed`);
      }
    }

    this.progress.set(null);
    this.outcome.set(outcome);
    this.finished.emit();
    await this.chats.load();
  }
}
