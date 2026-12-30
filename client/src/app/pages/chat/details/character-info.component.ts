import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { Character } from '@app/api/models';
import { PanelComponent } from '@app/ui/panel.component';

@Component({
  selector: 'app-character-info',
  imports: [PanelComponent, RouterLink],
  template: `
    @if (character(); as character) {
      <div class="grid grid-cols-1 gap-3">
        @if (character.avatarUrl; as url) {
          <img class="max-h-56 w-auto max-w-full border border-line" [src]="url" alt="" />
        }
        <div class="flex items-baseline gap-2">
          <h2 class="flex-1">{{ character.name }}</h2>
          <a class="action" [routerLink]="['/characters', character.id]">edit</a>
        </div>
        @for (section of sections(); track section.heading) {
          <app-panel [heading]="section.heading">
            <div class="wrap-anywhere whitespace-pre-wrap">{{ section.text }}</div>
          </app-panel>
        }
      </div>
    }
  `,
})
export class CharacterInfoComponent {
  private readonly api = inject(LibraryApi);

  readonly characterId = input.required<number>();
  protected readonly character = signal<Character | null>(null);

  protected readonly sections = computed(() => {
    const character = this.character();
    return [
      { heading: 'Description', text: character?.description },
      { heading: 'Personality', text: character?.personality },
      { heading: 'Scenario', text: character?.scenario },
      { heading: 'Creator notes', text: character?.creatorNotes },
    ].filter((section) => section.text);
  });

  constructor() {
    effect((onCleanup) => {
      let isOutdated = false;
      onCleanup(() => (isOutdated = true));
      void this.api.characters.get(this.characterId()).then((character) => {
        if (!isOutdated) {
          this.character.set(character);
        }
      });
    });
  }
}
