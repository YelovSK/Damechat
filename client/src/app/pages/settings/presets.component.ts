import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Preset, PresetInput } from '@app/api/models';
import { Library } from '@app/state/library';
import { Dialogs } from '@app/ui/dialogs';
import { RowActionDirective, SettingsRowComponent } from './settings-row.component';

interface Draft extends PresetInput {
  id: number | null;
}

@Component({
  selector: 'app-presets',
  imports: [FormsModule, NgTemplateOutlet, RowActionDirective, SettingsRowComponent],
  templateUrl: './presets.component.html',
})
export class PresetsComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  protected readonly library = inject(Library);
  protected readonly draft = signal<Draft | null>(null);

  /** Starts from the default preset, since most of its texts tend to stay the same. */
  protected add(): void {
    const { instructions, postHistoryInstructions, summaryInstructions } = this.library.presets().find((preset) => preset.isDefault)!;
    this.draft.set({ id: null, name: '', instructions, postHistoryInstructions, summaryInstructions });
  }

  protected edit({ isDefault, ...preset }: Preset): void {
    this.draft.set(preset);
  }

  protected copy({ isDefault, ...preset }: Preset): void {
    this.draft.set({ ...preset, id: null, name: `${preset.name} copy` });
  }

  protected async makeDefault(preset: Preset): Promise<void> {
    await this.api.presets.makeDefault(preset.id);
    await this.library.load();
  }

  protected async save({ id, ...input }: Draft): Promise<void> {
    await (id === null ? this.api.presets.create(input) : this.api.presets.update(id, input));
    this.draft.set(null);
    await this.library.load();
  }

  protected async delete(preset: Preset): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${preset.name}? Chats that use it go back to the default.`, 'Delete')) {
      await this.api.presets.delete(preset.id);
      await this.library.load();
    }
  }
}
