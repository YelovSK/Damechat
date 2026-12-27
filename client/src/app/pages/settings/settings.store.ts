import { inject, Injectable, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import type { Connection, ModelProfile, Persona, Preset } from '@app/api/models';

/** Lists that several sections of the settings page use. */
@Injectable()
export class SettingsStore {
  private readonly api = inject(LibraryApi);

  readonly connections = signal<Connection[]>([]);
  readonly modelProfiles = signal<ModelProfile[]>([]);
  readonly personas = signal<Persona[]>([]);
  readonly presets = signal<Preset[]>([]);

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
  }
}
