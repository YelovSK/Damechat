import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Persona, PersonaInput } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { SettingsStore } from './settings.store';

interface Draft extends PersonaInput {
  id: number | null;
}

@Component({
  selector: 'app-personas',
  imports: [FormsModule],
  templateUrl: './personas.component.html',
})
export class PersonasComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  protected readonly store = inject(SettingsStore);
  protected readonly draft = signal<Draft | null>(null);

  protected async save({ id, ...input }: Draft): Promise<void> {
    await (id === null ? this.api.personas.create(input) : this.api.personas.update(id, input));
    this.draft.set(null);
    await this.store.load();
  }

  protected async delete(persona: Persona): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${persona.name}?`, 'Delete')) {
      await this.api.personas.delete(persona.id);
      await this.store.load();
    }
  }
}
