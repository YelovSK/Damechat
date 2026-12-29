import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { ModelInfo, ModelProfile, ModelProfileInput } from '@app/api/models';
import { Library } from '@app/state/library';
import { Dialogs } from '@app/ui/dialogs';
import { Toasts } from '@app/ui/toasts';
import { ModelFieldComponent } from './model-field.component';
import { RowActionDirective, SettingsRowComponent } from './settings-row.component';

interface Draft extends Omit<ModelProfileInput, 'extraBody'> {
  id: number | null;
  extraBody: string;
}

@Component({
  selector: 'app-model-profiles',
  imports: [FormsModule, ModelFieldComponent, NgTemplateOutlet, RowActionDirective, SettingsRowComponent],
  templateUrl: './model-profiles.component.html',
})
export class ModelProfilesComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  private readonly toasts = inject(Toasts);
  protected readonly library = inject(Library);
  protected readonly draft = signal<Draft | null>(null);
  protected readonly models = signal<ModelInfo[]>([]);

  protected add(): void {
    this.open({
      id: null,
      name: '',
      connectionId: this.library.connections()[0].id,
      model: '',
      contextTokens: 32000,
      maxOutputTokens: null,
      temperature: null,
      topP: null,
      extraBody: '',
    });
  }

  protected edit({ isDefault, ...profile }: ModelProfile): void {
    this.open({ ...profile, extraBody: profile.extraBody ? JSON.stringify(profile.extraBody, null, 2) : '' });
  }

  protected async loadModels(connectionId: number): Promise<void> {
    this.models.set([]);
    this.models.set(await this.api.listModels(connectionId));
  }

  /** The name follows the model, unless the user chose one of their own. */
  protected setModel(draft: Draft, id: string): void {
    if (!draft.name || draft.name === this.nameOf(draft.model)) {
      draft.name = this.nameOf(id);
    }

    draft.model = id;
    draft.contextTokens = this.find(id)?.contextLength ?? draft.contextTokens;
  }

  protected async save({ id, ...draft }: Draft): Promise<void> {
    let extraBody: object | null;
    try {
      extraBody = draft.extraBody.trim() ? JSON.parse(draft.extraBody) : null;
    } catch {
      this.toasts.error("The extra body isn't valid JSON.");
      return;
    }

    const input = { ...draft, extraBody };
    await (id === null ? this.api.modelProfiles.create(input) : this.api.modelProfiles.update(id, input));
    this.draft.set(null);
    await this.library.load();
  }

  protected async makeDefault(profile: ModelProfile): Promise<void> {
    await this.api.modelProfiles.makeDefault(profile.id);
    await this.library.load();
  }

  protected async delete(profile: ModelProfile): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${profile.name}?`, 'Delete')) {
      await this.api.modelProfiles.delete(profile.id);
      await this.library.load();
    }
  }

  private find(id: string): ModelInfo | undefined {
    return this.models().find((model) => model.id === id);
  }

  private nameOf(id: string): string {
    return this.find(id)?.name ?? id;
  }

  private open(draft: Draft): void {
    this.draft.set(draft);
    void this.loadModels(draft.connectionId);
  }
}
