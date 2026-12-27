import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Preset, PresetInput } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { SettingsStore } from './settings.store';

interface Draft extends PresetInput {
  id: number | null;
}

@Component({
  selector: 'app-presets',
  imports: [FormsModule],
  templateUrl: './presets.component.html',
})
export class PresetsComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  protected readonly store = inject(SettingsStore);
  protected readonly draft = signal<Draft | null>(null);

  /** Starts from the default preset, since most of its texts tend to stay the same. */
  protected async add(): Promise<void> {
    const { defaultPresetId } = await this.api.getSettings();
    const preset = this.store.presets().find((candidate) => candidate.id === defaultPresetId)!;
    this.draft.set({ ...preset, id: null, name: '' });
  }

  protected edit(preset: Preset): void {
    this.draft.set({ ...preset });
  }

  protected copy(preset: Preset): void {
    this.draft.set({ ...preset, id: null, name: `${preset.name} copy` });
  }

  protected async save({ id, ...input }: Draft): Promise<void> {
    await (id === null ? this.api.presets.create(input) : this.api.presets.update(id, input));
    this.draft.set(null);
    await this.store.load();
  }

  protected async delete(preset: Preset): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${preset.name}? Chats that use it go back to the default.`, 'Delete')) {
      await this.api.presets.delete(preset.id);
      await this.store.load();
    }
  }
}
