import { inject, Injectable } from '@angular/core';
import { Collection, Http } from './http';
import type {
  Character,
  CharacterInput,
  CharacterListItem,
  Connection,
  ConnectionInput,
  Lorebook,
  LorebookInput,
  LorebookListItem,
  ModelInfo,
  ModelProfile,
  ModelProfileInput,
  Persona,
  PersonaInput,
  Settings,
} from './models';

/** Everything chats are made from. */
@Injectable({ providedIn: 'root' })
export class LibraryApi {
  private readonly http = inject(Http);

  readonly characters = new Collection<Character, CharacterInput, CharacterListItem>(this.http, '/characters');
  readonly lorebooks = new Collection<Lorebook, LorebookInput, LorebookListItem>(this.http, '/lorebooks');
  readonly personas = new Collection<Persona, PersonaInput>(this.http, '/personas');
  readonly connections = new Collection<Connection, ConnectionInput>(this.http, '/connections');
  readonly modelProfiles = new Collection<ModelProfile, ModelProfileInput>(this.http, '/model-profiles');

  importCharacter(card: File): Promise<Character> {
    return this.http.post('/characters/import', card);
  }

  setAvatar(characterId: number, image: File): Promise<void> {
    return this.http.put(`/characters/${characterId}/avatar`, image);
  }

  avatarUrl(character: { id: number; updatedAt: string }): string {
    return `/api/characters/${character.id}/avatar?v=${character.updatedAt}`;
  }

  listModels(connectionId: number): Promise<ModelInfo[]> {
    return this.http.get(`/connections/${connectionId}/models`);
  }

  getSettings(): Promise<Settings> {
    return this.http.get('/settings');
  }

  updateSettings(settings: Settings): Promise<Settings> {
    return this.http.put('/settings', settings);
  }
}
