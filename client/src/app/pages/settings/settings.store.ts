import { inject, Injectable, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import type { Connection, ModelProfile, Persona } from '@app/api/models';

/** Lists that several sections of the settings page use. */
@Injectable()
export class SettingsStore {
  private readonly api = inject(LibraryApi);

  readonly connections = signal<Connection[]>([]);
  readonly modelProfiles = signal<ModelProfile[]>([]);
  readonly personas = signal<Persona[]>([]);

  async load(): Promise<void> {
    const [connections, modelProfiles, personas] = await Promise.all([
      this.api.connections.list(),
      this.api.modelProfiles.list(),
      this.api.personas.list(),
    ]);
    this.connections.set(connections);
    this.modelProfiles.set(modelProfiles);
    this.personas.set(personas);
  }
}
