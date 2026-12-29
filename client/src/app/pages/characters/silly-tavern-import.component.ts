import { DialogRef } from '@angular/cdk/dialog';
import { Component, computed, inject, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import { ChatList } from '@app/state/chat-list';
import { Library } from '@app/state/library';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { readFolder, type SillyTavernFolder } from './silly-tavern-folder';

interface Outcome {
  characters: number;
  chats: number;
  problems: string[];
}

type Step =
  | { kind: 'explain'; wrongFolder: string | null }
  | { kind: 'check'; name: string; folder: SillyTavernFolder }
  | { kind: 'import'; name: string; done: number; total: number }
  | { kind: 'done'; outcome: Outcome };

/** Moves characters and their chats over from SillyTavern, one character at a time so that one bad file can't sink the rest. */
@Component({
  selector: 'app-silly-tavern-import',
  imports: [FileButtonComponent],
  host: { class: 'grid max-h-[90dvh] w-140 max-w-[90vw] gap-4 overflow-auto border border-line-strong bg-surface p-4' },
  template: `
    <h2>Import from SillyTavern</h2>
    @let current = step();
    @switch (current.kind) {
      @case ('explain') {
        @if (current.wrongFolder; as name) {
          <p class="text-error" role="alert">There are no characters in “{{ name }}”.</p>
        }
        <div>
          <p>Pick your user folder. It's inside the SillyTavern folder:</p>
          <p class="mt-1 text-bright">SillyTavern/data/default-user</p>
        </div>
        <dl class="grid gap-x-4 gap-y-2 sm:grid-cols-[auto_1fr]">
          <dt class="text-dim">Brings over</dt>
          <dd>characters with their pictures and lorebooks, chats with all swipes and branches, and the names you played as</dd>
          <dt class="text-dim">Leaves alone</dt>
          <dd>settings, API keys, presets, persona descriptions, group chats, and chats you never wrote in</dd>
        </dl>
        <p class="text-xs text-dim">
          You can run it again later, only what's new gets added. Your browser may ask about uploading the whole folder, but only the characters and chats
          are sent.
        </p>
        <div class="flex justify-end gap-2">
          <button type="button" class="button" (click)="ref.close()">Cancel</button>
          <app-file-button label="Choose folder" look="button-primary" [folder]="true" (picked)="check($event)" />
        </div>
      }
      @case ('check') {
        <p>
          Found <span class="text-bright">{{ current.folder.characters.length }}</span>
          {{ current.folder.characters.length === 1 ? 'character' : 'characters' }} and <span class="text-bright">{{ chatFiles() }}</span>
          {{ chatFiles() === 1 ? 'chat file' : 'chat files' }} in “{{ current.name }}”. Every branch is a file of its own.
        </p>
        @if (current.folder.orphans.length > 0) {
          <div>
            <p>These have chats but no character card, so they are left out:</p>
            <ul class="mt-1 max-h-40 overflow-auto wrap-anywhere text-dim">
              @for (name of current.folder.orphans; track name) {
                <li>{{ name }}</li>
              }
            </ul>
          </div>
        }
        <div class="flex flex-wrap justify-end gap-2">
          <app-file-button class="mr-auto" label="Other folder" look="button" [folder]="true" (picked)="check($event)" />
          <button type="button" class="button" (click)="ref.close()">Cancel</button>
          <button type="button" class="button-primary" (click)="import(current.folder)">Import</button>
        </div>
      }
      @case ('import') {
        <div role="status">
          <p class="truncate">{{ current.done + 1 }}/{{ current.total }} {{ current.name }}</p>
          <div class="mt-2 h-1.5 bg-raised"><div class="h-full bg-live" [style.width.%]="(current.done / current.total) * 100"></div></div>
        </div>
      }
      @case ('done') {
        <div role="status">
          <p>New characters: {{ current.outcome.characters }}, new chats: {{ current.outcome.chats }}</p>
          @if (current.outcome.problems.length > 0) {
            <ul class="mt-2 max-h-60 overflow-auto wrap-anywhere text-error">
              @for (problem of current.outcome.problems; track $index) {
                <li>{{ problem }}</li>
              }
            </ul>
          }
        </div>
        <div class="flex justify-end"><button type="button" class="button-primary" (click)="ref.close()">Done</button></div>
      }
    }
  `,
})
export class SillyTavernImportComponent {
  private readonly api = inject(LibraryApi);
  private readonly chats = inject(ChatList);
  private readonly library = inject(Library);
  protected readonly ref = inject(DialogRef);

  protected readonly step = signal<Step>({ kind: 'explain', wrongFolder: null });
  protected readonly chatFiles = computed(() => {
    const step = this.step();
    return step.kind === 'check' ? step.folder.characters.reduce((sum, character) => sum + character.chats.length, 0) : 0;
  });

  protected check(files: File[]): void {
    const name = files[0].webkitRelativePath.split('/')[0];
    const folder = readFolder(files);
    this.step.set(folder.characters.length > 0 ? { kind: 'check', name, folder } : { kind: 'explain', wrongFolder: name });
  }

  protected async import({ characters }: SillyTavernFolder): Promise<void> {
    const outcome: Outcome = { characters: 0, chats: 0, problems: [] };
    this.ref.disableClose = true;
    for (const [done, { card, chats }] of characters.entries()) {
      this.step.set({ kind: 'import', name: card.name, done, total: characters.length });
      try {
        const summary = await this.api.importFromSillyTavern(card, chats);
        outcome.characters += summary.isNewCharacter ? 1 : 0;
        outcome.chats += summary.chats;
        outcome.problems.push(...summary.unreadableChats.map((name) => `${name}: not a readable chat`));
      } catch {
        outcome.problems.push(`${card.name}: failed`);
      }
    }

    this.step.set({ kind: 'done', outcome });
    this.ref.disableClose = false;
    // The names the user played as have become personas.
    await Promise.all([this.chats.load(), this.library.load()]);
  }
}
