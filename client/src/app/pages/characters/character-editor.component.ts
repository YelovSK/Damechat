import { Component, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { Character, LorebookListItem } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';
import { Dialogs } from '@app/ui/dialogs';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { PanelComponent } from '@app/ui/panel.component';
import { Toasts } from '@app/ui/toasts';

type TextField = 'description' | 'personality' | 'scenario' | 'exampleDialogue' | 'instructions' | 'postHistoryInstructions' | 'creatorNotes';

@Component({
  selector: 'app-character-editor',
  imports: [FileButtonComponent, FormsModule, PanelComponent],
  templateUrl: './character-editor.component.html',
})
export class CharacterEditorComponent {
  private readonly api = inject(LibraryApi);
  protected readonly actions = inject(ChatActions);
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);

  readonly id = input.required<string>();
  protected readonly character = signal<Character | null>(null);
  protected readonly lorebooks = signal<LorebookListItem[]>([]);

  protected readonly textFields: { key: TextField; label: string }[] = [
    { key: 'description', label: 'Description' },
    { key: 'personality', label: 'Personality' },
    { key: 'scenario', label: 'Scenario' },
    { key: 'exampleDialogue', label: 'Example dialogue' },
    { key: 'instructions', label: 'Instructions (replace the global ones, {{original}} inserts them)' },
    { key: 'postHistoryInstructions', label: 'Post-history instructions (replace the global ones)' },
    { key: 'creatorNotes', label: 'Creator notes (never sent)' },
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
    this.character.set(await this.api.characters.update(character.id, character));
    this.toasts.info('Character saved');
  }

  protected async setAvatar(character: Character, image: File): Promise<void> {
    await this.api.setCharacterAvatar(character.id, image);

    // Only the image, so that unsaved changes to the rest survive.
    const { avatarUrl } = await this.api.characters.get(character.id);
    this.character.set({ ...character, avatarUrl });
  }

  protected async delete(character: Character): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${character.name}?`, 'Delete')) {
      await this.api.characters.delete(character.id);
      await this.router.navigate(['/characters']);
    }
  }

  private async load(id: number): Promise<void> {
    const [character, lorebooks] = await Promise.all([this.api.characters.get(id), this.api.lorebooks.list()]);
    this.character.set(character);
    this.lorebooks.set(lorebooks);
  }
}
