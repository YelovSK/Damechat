import { Component, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { Character, LorebookListItem } from '@app/api/models';
import { ChatList } from '@app/state/chat-list';
import { Dialogs } from '@app/ui/dialogs';
import { Edited } from '@app/ui/edited';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { PanelComponent } from '@app/ui/panel.component';
import { Toasts } from '@app/ui/toasts';

type TextField = 'description' | 'personality' | 'scenario' | 'exampleDialogue' | 'instructions' | 'postHistoryInstructions' | 'creatorNotes';

@Component({
  selector: 'app-character-editor',
  imports: [FileButtonComponent, FormsModule, PanelComponent, RouterLink],
  templateUrl: './character-editor.component.html',
})
export class CharacterEditorComponent {
  private readonly api = inject(LibraryApi);
  private readonly chats = inject(ChatList);
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);

  readonly id = input.required<string>();
  readonly edited = new Edited<Character>();
  protected readonly lorebooks = signal<LorebookListItem[]>([]);

  protected readonly textFields: { key: TextField; label: string; note?: string }[] = [
    { key: 'description', label: 'Description' },
    { key: 'personality', label: 'Personality' },
    { key: 'scenario', label: 'Scenario' },
    { key: 'exampleDialogue', label: 'Example dialogue' },
    { key: 'instructions', label: 'Instructions', note: "replace the preset's, {{original}} inserts them" },
    { key: 'postHistoryInstructions', label: 'Post-history instructions', note: "replace the preset's" },
    { key: 'creatorNotes', label: 'Creator notes', note: 'never sent' },
  ];

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.load(id));
    });
  }

  protected toggleLorebook(character: Character, id: number): void {
    character.lorebookIds = character.lorebookIds.includes(id)
      ? character.lorebookIds.filter((other) => other !== id)
      : [...character.lorebookIds, id];
  }

  protected async save(character: Character): Promise<void> {
    this.edited.reset(await this.api.characters.update(character.id, character));
    this.toasts.info('Character saved');
  }

  protected async setAvatar(character: Character, image: File): Promise<void> {
    await this.api.setCharacterAvatar(character.id, image);
    const { avatarUrl } = await this.api.characters.get(character.id);
    this.edited.patch({ avatarUrl });
  }

  protected async delete(character: Character): Promise<void> {
    // Chats may have been started on another device since the list was loaded.
    await this.chats.load();
    const count = this.chats.chats().filter((chat) => chat.character.id === character.id).length;
    const chats = count === 0 ? '' : count === 1 ? ' and 1 chat' : ` and ${count} chats`;
    if (await this.dialogs.confirm(`Delete ${character.name}${chats}?`, 'Delete')) {
      await this.api.characters.delete(character.id);
      this.edited.reset(null);
      await Promise.all([this.chats.load(), this.router.navigate(['/characters'])]);
    }
  }

  private async load(id: number): Promise<void> {
    const [character, lorebooks] = await Promise.all([this.api.characters.get(id), this.api.lorebooks.list()]);
    this.edited.reset(character);
    this.lorebooks.set(lorebooks);
  }
}
