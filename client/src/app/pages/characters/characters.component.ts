import { Dialog } from '@angular/cdk/dialog';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { CharacterListItem } from '@app/api/models';
import { ChatList } from '@app/state/chat-list';
import { AvatarComponent } from '@app/ui/avatar.component';
import { Dialogs } from '@app/ui/dialogs';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { matches } from '@app/ui/matches';
import { firstValueFrom } from 'rxjs';
import { SillyTavernImportComponent } from './silly-tavern-import.component';

@Component({
  selector: 'app-characters',
  imports: [AvatarComponent, DatePipe, FileButtonComponent, RouterLink],
  templateUrl: './characters.component.html',
})
export class CharactersComponent {
  private readonly dialog = inject(Dialog);
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  private readonly api = inject(LibraryApi);
  private readonly chats = inject(ChatList);

  protected readonly characters = signal<CharacterListItem[] | null>(null);

  protected readonly query = signal('');

  /** By character id, the most recently used character first. */
  protected readonly chatsOf = computed(() => new Map(this.chats.byCharacter().map((chats) => [chats[0].character.id, chats])));

  /** Those with chats come first, in the same order as their chats. The rest stay sorted by name. */
  protected readonly found = computed(() => {
    const ranks = new Map([...this.chatsOf().keys()].map((id, rank) => [id, rank]));
    const rankOf = (character: CharacterListItem) => ranks.get(character.id) ?? ranks.size;
    return (this.characters() ?? [])
      .filter((character) => matches(this.query(), [character.name, character.description]))
      .sort((a, b) => rankOf(a) - rankOf(b));
  });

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

  protected async importFromSillyTavern(): Promise<void> {
    const ref = this.dialog.open(SillyTavernImportComponent, { ariaLabel: 'Import from SillyTavern', backdropClass: 'bg-background/70' });
    await firstValueFrom(ref.closed);
    await this.load();
  }

  private async load(): Promise<void> {
    this.characters.set(await this.api.characters.list());
  }
}
