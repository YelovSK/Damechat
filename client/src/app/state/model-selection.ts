import { computed, inject, Injectable, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import type { ModelProfile } from '@app/api/models';

const STORAGE_KEY = 'selected-model-profiles';
const MODEL_COLORS = 8;

/** The models that write the next replies. */
@Injectable({ providedIn: 'root' })
export class ModelSelection {
  private readonly api = inject(LibraryApi);
  private readonly picked = signal<number[]>(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]'));
  private readonly defaultId = signal<number | null>(null);

  readonly profiles = signal<ModelProfile[]>([]);

  /** What the user picked. Empty means the default from the settings. */
  readonly pickedIds = computed(() => this.picked().filter((id) => this.profiles().some((profile) => profile.id === id)));

  /** The picked profiles, or else the default one. */
  readonly active = computed(() => {
    const ids = this.pickedIds().length > 0 ? this.pickedIds() : [this.defaultId()];
    return ids.flatMap((id) => this.profiles().find((profile) => profile.id === id) ?? []);
  });

  // By age, so that adding a model doesn't change the colors of the others.
  private readonly models = computed(() => [
    ...new Set([...this.profiles()].sort((a, b) => a.id - b.id).map((profile) => profile.model)),
  ]);

  async load(): Promise<void> {
    const [profiles, settings] = await Promise.all([this.api.modelProfiles.list(), this.api.getSettings()]);
    this.profiles.set(profiles);
    this.defaultId.set(settings.defaultModelProfileId);
  }

  toggle(id: number): void {
    const picked = this.pickedIds();
    this.picked.set(picked.includes(id) ? picked.filter((other) => other !== id) : [...picked, id]);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(this.picked()));
  }

  /** The model's own color, or a neutral one for models that are no longer set up. */
  colorOf(model: string): string {
    const index = this.models().indexOf(model);
    return index < 0 ? 'var(--color-dim)' : `var(--color-model-${(index % MODEL_COLORS) + 1})`;
  }
}
