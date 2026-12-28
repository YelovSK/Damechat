import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Connection, ConnectionInput } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { RowActionDirective, SettingsRowComponent } from './settings-row.component';
import { SettingsStore } from './settings.store';

interface Draft extends ConnectionInput {
  id: number | null;
}

@Component({
  selector: 'app-connections',
  imports: [FormsModule, NgTemplateOutlet, RowActionDirective, SettingsRowComponent],
  templateUrl: './connections.component.html',
})
export class ConnectionsComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  protected readonly store = inject(SettingsStore);
  protected readonly draft = signal<Draft | null>(null);

  protected add(): void {
    this.draft.set({ id: null, name: 'OpenRouter', baseUrl: 'https://openrouter.ai/api/v1', apiKey: null });
  }

  protected edit({ id, name, baseUrl }: Connection): void {
    this.draft.set({ id, name, baseUrl, apiKey: null });
  }

  protected async save({ id, ...input }: Draft): Promise<void> {
    await (id === null ? this.api.connections.create(input) : this.api.connections.update(id, input));
    this.draft.set(null);
    await this.store.load();
  }

  protected async delete(connection: Connection): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${connection.name}?`, 'Delete')) {
      await this.api.connections.delete(connection.id);
      await this.store.load();
    }
  }
}
