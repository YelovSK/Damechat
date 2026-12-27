import { inject, Injectable } from '@angular/core';
import { Collection, CollectionWithDefault, Http } from './http';
import type {
  Character,
  CharacterInput,
  CharacterListItem,
  Connection,
  ConnectionInput,
  ImportSummary,
  Lorebook,
  LorebookInput,
  LorebookListItem,
  ModelInfo,
  ModelProfile,
  ModelProfileInput,
  Persona,
  PersonaInput,
  Preset,
  PresetInput,
  Settings,
} from './models';

/** Everything chats are made from. */
@Injectable({ providedIn: 'root' })
export class LibraryApi {
  private readonly http = inject(Http);

  readonly characters = new Collection<Character, CharacterInput, CharacterListItem>(this.http, '/characters');
  readonly lorebooks = new Collection<Lorebook, LorebookInput, LorebookListItem>(this.http, '/lorebooks');
  readonly personas = new CollectionWithDefault<Persona, PersonaInput>(this.http, '/personas');
  readonly presets = new CollectionWithDefault<Preset, PresetInput>(this.http, '/presets');
  readonly connections = new Collection<Connection, ConnectionInput>(this.http, '/connections');
  readonly modelProfiles = new CollectionWithDefault<ModelProfile, ModelProfileInput>(this.http, '/model-profiles');

  importCharacter(card: File): Promise<Character> {
    return this.http.post('/characters/import', card);
  }

  importFromSillyTavern(card: File, chats: File[]): Promise<ImportSummary> {
    const form = new FormData();
    form.append('card', card, card.name);
    chats.forEach((chat) => form.append('chats', chat, chat.name));
    return this.http.post('/sillytavern/characters', form);
  }

  setCharacterAvatar(id: number, image: File): Promise<void> {
    return this.http.put(`/characters/${id}/avatar`, image);
  }

  setPersonaAvatar(id: number, image: File): Promise<void> {
    return this.http.put(`/personas/${id}/avatar`, image);
  }

  removeDefaultPersona(id: number): Promise<void> {
    return this.http.delete(`/personas/${id}/default`);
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
