import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { CharacterListItem } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';
import { Dialogs } from '@app/ui/dialogs';

@Component({
  selector: 'app-characters',
  imports: [RouterLink],
  templateUrl: './characters.component.html',
})
export class CharactersComponent {
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  protected readonly actions = inject(ChatActions);
  protected readonly api = inject(LibraryApi);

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

  protected async import(input: HTMLInputElement): Promise<void> {
    const cards = [...(input.files ?? [])];
    input.value = '';
    try {
      for (const card of cards) {
        await this.api.importCharacter(card);
      }
    } finally {
      await this.load();
    }
  }

  private async load(): Promise<void> {
    this.characters.set(await this.api.characters.list());
  }
}
