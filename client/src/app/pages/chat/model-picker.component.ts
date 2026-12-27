import { Component, inject, model, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import type { ModelProfile } from '@app/api/models';

const STORAGE_KEY = 'selected-model-profiles';

/** Picks the models that write the next replies. None means the default from the settings. */
@Component({
  selector: 'app-model-picker',
  template: `
    @for (profile of profiles(); track profile.id) {
      <label class="row">
        <input type="checkbox" [checked]="selected().includes(profile.id)" (change)="toggle(profile.id)" />
        {{ profile.name }}
      </label>
    } @empty {
      <small>Add a model in the settings first.</small>
    }
    @if (profiles().length > 0 && selected().length === 0) {
      <small>The default model</small>
    }
  `,
})
export class ModelPickerComponent {
  private readonly api = inject(LibraryApi);

  readonly selected = model.required<number[]>();
  protected readonly profiles = signal<ModelProfile[]>([]);

  constructor() {
    void this.load();
  }

  protected toggle(id: number): void {
    this.selected.update((selected) => (selected.includes(id) ? selected.filter((other) => other !== id) : [...selected, id]));
    localStorage.setItem(STORAGE_KEY, JSON.stringify(this.selected()));
  }

  private async load(): Promise<void> {
    const profiles = await this.api.modelProfiles.list();
    const stored: number[] = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');
    this.profiles.set(profiles);
    this.selected.set(stored.filter((id) => profiles.some((profile) => profile.id === id)));
  }
}
