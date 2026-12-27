import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { ModelInfo, ModelProfile, ModelProfileInput } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { Toasts } from '@app/ui/toasts';
import { SettingsStore } from './settings.store';

interface Draft extends Omit<ModelProfileInput, 'extraBody'> {
  id: number | null;
  extraBody: string;
}

@Component({
  selector: 'app-model-profiles',
  imports: [FormsModule],
  templateUrl: './model-profiles.component.html',
})
export class ModelProfilesComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  private readonly toasts = inject(Toasts);
  protected readonly store = inject(SettingsStore);
  protected readonly draft = signal<Draft | null>(null);
  protected readonly models = signal<ModelInfo[]>([]);

  protected add(): void {
    this.open({
      id: null,
      name: '',
      connectionId: this.store.connections()[0].id,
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

  protected onModelPicked(draft: Draft): void {
    const model = this.models().find((candidate) => candidate.id === draft.model);
    if (model) {
      draft.name ||= model.name ?? model.id;
      draft.contextTokens = model.contextLength ?? draft.contextTokens;
    }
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
    await this.store.load();
  }

  protected async makeDefault(profile: ModelProfile): Promise<void> {
    await this.api.modelProfiles.makeDefault(profile.id);
    await this.store.load();
  }

  protected async removeDefault(profile: ModelProfile): Promise<void> {
    await this.api.modelProfiles.removeDefault(profile.id);
    await this.store.load();
  }

  protected async delete(profile: ModelProfile): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${profile.name}?`, 'Delete')) {
      await this.api.modelProfiles.delete(profile.id);
      await this.store.load();
    }
  }

  private open(draft: Draft): void {
    this.draft.set(draft);
    void this.loadModels(draft.connectionId);
  }
}
