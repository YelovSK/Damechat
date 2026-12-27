import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { CharacterListItem } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';
import { AvatarComponent } from '@app/ui/avatar.component';
import { Dialogs } from '@app/ui/dialogs';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { SillyTavernImportComponent } from './silly-tavern-import.component';

@Component({
  selector: 'app-characters',
  imports: [AvatarComponent, FileButtonComponent, RouterLink, SillyTavernImportComponent],
  templateUrl: './characters.component.html',
})
export class CharactersComponent {
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  protected readonly actions = inject(ChatActions);
  private readonly api = inject(LibraryApi);

  protected readonly characters = signal<CharacterListItem[]>([]);

  constructor() {
    void this.load();
  }

  protected async create(): Promise<void> {
    const name = await this.dialogs.prompt('Character name', 'Create');
    if (!name) {
      return;
    }

    const character = await this.api.characters.create({
      name,
      description: '',
      personality: '',
      scenario: '',
      exampleDialogue: '',
      instructions: '',
      postHistoryInstructions: '',
      creatorNotes: '',
      greetings: [],
      lorebookIds: [],
    });
    await this.router.navigate(['/characters', character.id]);
  }

  protected async import(cards: File[]): Promise<void> {
    try {
      for (const card of cards) {
        await this.api.importCharacter(card);
      }
    } finally {
      await this.load();
    }
  }

  protected async load(): Promise<void> {
    this.characters.set(await this.api.characters.list());
  }
}
