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

  readonly profiles = signal<ModelProfile[]>([]);

  /** What the user picked. Empty means the default. */
  readonly pickedIds = computed(() => this.picked().filter((id) => this.profiles().some((profile) => profile.id === id)));

  /** The picked profiles, or else the default one. */
  readonly active = computed(() => {
    const ids = this.pickedIds();
    return ids.length > 0
      ? ids.map((id) => this.profiles().find((profile) => profile.id === id)!)
      : this.profiles().filter((profile) => profile.isDefault);
  });

  // By age, so that adding a model doesn't change the colors of the others.
  private readonly models = computed(() => [
    ...new Set([...this.profiles()].sort((a, b) => a.id - b.id).map((profile) => profile.model)),
  ]);

  async load(): Promise<void> {
    this.profiles.set(await this.api.modelProfiles.list());
  }

  /** Adds a model to the active ones or takes it out. Without any left, the default is active again. */
  toggle(id: number): void {
    const active = this.active().map((profile) => profile.id);
    this.picked.set(active.includes(id) ? active.filter((other) => other !== id) : [...active, id]);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(this.picked()));
  }

  /** The model's own color, or a neutral one for models that are no longer set up. */
  colorOf(model: string): string {
    const index = this.models().indexOf(model);
    return index < 0 ? 'var(--color-dim)' : `var(--color-model-${(index % MODEL_COLORS) + 1})`;
  }
}
