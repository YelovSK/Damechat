import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Persona, PersonaInput } from '@app/api/models';
import { AvatarComponent } from '@app/ui/avatar.component';
import { Dialogs } from '@app/ui/dialogs';
import { FileButtonComponent } from '@app/ui/file-button.component';
import { RowActionDirective, SettingsRowComponent } from './settings-row.component';
import { SettingsStore } from './settings.store';

interface Draft extends PersonaInput {
  id: number | null;
  /** Null keeps the current image. */
  image: File | null;
}

@Component({
  selector: 'app-personas',
  imports: [AvatarComponent, FileButtonComponent, FormsModule, NgTemplateOutlet, RowActionDirective, SettingsRowComponent],
  templateUrl: './personas.component.html',
})
export class PersonasComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  protected readonly store = inject(SettingsStore);
  protected readonly draft = signal<Draft | null>(null);

  protected add(): void {
    this.draft.set({ id: null, name: '', description: '', image: null });
  }

  protected edit({ id, name, description }: Persona): void {
    this.draft.set({ id, name, description, image: null });
  }

  protected async save({ id, image, ...input }: Draft): Promise<void> {
    const persona = await (id === null ? this.api.personas.create(input) : this.api.personas.update(id, input));

    // From here on the persona exists, so trying again after a rejected image must not create another.
    this.draft.set({ id: persona.id, image, ...input });
    try {
      if (image) {
        await this.api.setPersonaAvatar(persona.id, image);
      }
      this.draft.set(null);
    } finally {
      await this.store.load();
    }
  }

  protected async makeDefault(persona: Persona): Promise<void> {
    await this.api.personas.makeDefault(persona.id);
    await this.store.load();
  }

  protected async removeDefault(persona: Persona): Promise<void> {
    await this.api.removeDefaultPersona(persona.id);
    await this.store.load();
  }

  protected async delete(persona: Persona): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${persona.name}?`, 'Delete')) {
      await this.api.personas.delete(persona.id);
      await this.store.load();
    }
  }
}
