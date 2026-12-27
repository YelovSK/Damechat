import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Persona, PersonaInput } from '@app/api/models';
import { SettingsStore } from './settings.store';

interface Draft extends PersonaInput {
  id: number | null;
}

@Component({
  selector: 'app-personas',
  imports: [FormsModule],
  template: `
    @for (persona of store.personas(); track persona.id) {
      <div class="row">
        {{ persona.name }}
        <button type="button" (click)="draft.set({ id: persona.id, name: persona.name, description: persona.description })">Edit</button>
        <button type="button" (click)="delete(persona)">Delete</button>
      </div>
    }

    @if (draft(); as draft) {
      <form class="panel form" (ngSubmit)="save(draft)">
        <label>Name <input name="name" required [(ngModel)]="draft.name" /></label>
        <label>Description <textarea name="description" [(ngModel)]="draft.description"></textarea></label>
        <div class="row">
          <button type="submit">Save</button>
          <button type="button" (click)="this.draft.set(null)">Cancel</button>
        </div>
      </form>
    } @else {
      <button type="button" (click)="draft.set({ id: null, name: '', description: '' })">Add persona</button>
    }
  `,
})
export class PersonasComponent {
  private readonly api = inject(LibraryApi);
  protected readonly store = inject(SettingsStore);
  protected readonly draft = signal<Draft | null>(null);

  protected async save({ id, ...input }: Draft): Promise<void> {
    await (id === null ? this.api.personas.create(input) : this.api.personas.update(id, input));
    this.draft.set(null);
    await this.store.load();
  }

  protected async delete(persona: Persona): Promise<void> {
    if (confirm(`Delete ${persona.name}?`)) {
      await this.api.personas.delete(persona.id);
      await this.store.load();
    }
  }
}
