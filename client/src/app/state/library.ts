import { inject, Injectable, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import type { Connection, ModelProfile, Persona, Preset } from '@app/api/models';

/** What chats can be set up with. Has to be loaded again after a change to any of it. */
@Injectable({ providedIn: 'root' })
export class Library {
  private readonly api = inject(LibraryApi);

  readonly connections = signal<Connection[]>([]);
  readonly modelProfiles = signal<ModelProfile[]>([]);
  readonly personas = signal<Persona[]>([]);
  readonly presets = signal<Preset[]>([]);
  readonly isLoaded = signal(false);

  async load(): Promise<void> {
    const [connections, modelProfiles, personas, presets] = await Promise.all([
      this.api.connections.list(),
      this.api.modelProfiles.list(),
      this.api.personas.list(),
      this.api.presets.list(),
    ]);
    this.connections.set(connections);
    this.modelProfiles.set(modelProfiles);
    this.personas.set(personas);
    this.presets.set(presets);
    this.isLoaded.set(true);
  }
}
