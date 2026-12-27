import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ChatApi } from '@app/api/chat.api';
import { LibraryApi } from '@app/api/library.api';
import type { CharacterListItem } from '@app/api/models';

@Component({
  selector: 'app-characters',
  imports: [RouterLink],
  templateUrl: './characters.component.html',
})
export class CharactersComponent {
  protected readonly api = inject(LibraryApi);
  private readonly chats = inject(ChatApi);
  private readonly router = inject(Router);

  protected readonly characters = signal<CharacterListItem[]>([]);

  constructor() {
    void this.load();
  }

  protected async create(): Promise<void> {
    const name = prompt('Character name');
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

  protected async startChat(characterId: number): Promise<void> {
    const chat = await this.chats.create(characterId);
    await this.router.navigate(['/chats', chat.id]);
  }

  private async load(): Promise<void> {
    this.characters.set(await this.api.characters.list());
  }
}
