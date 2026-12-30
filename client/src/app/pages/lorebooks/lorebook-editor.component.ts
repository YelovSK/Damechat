import { Component, effect, inject, input, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { LoreEntry, Lorebook } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';
import { Edited } from '@app/ui/edited';
import { PanelComponent } from '@app/ui/panel.component';
import { Toasts } from '@app/ui/toasts';

@Component({
  selector: 'app-lorebook-editor',
  imports: [FormsModule, PanelComponent],
  templateUrl: './lorebook-editor.component.html',
})
export class LorebookEditorComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);

  readonly id = input.required<string>();
  readonly edited = new Edited<Lorebook>();

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.api.lorebooks.get(id).then((lorebook) => this.edited.reset(lorebook)));
    });
  }

  protected setKeys(entry: LoreEntry, keys: string): void {
    entry.keys = keys
      .split(',')
      .map((key) => key.trim())
      .filter((key) => key);
  }

  protected addEntry(lorebook: Lorebook): void {
    lorebook.entries.push({ title: '', content: '', keys: [], isConstant: false, isEnabled: true });
  }

  protected async save(lorebook: Lorebook): Promise<void> {
    this.edited.reset(await this.api.lorebooks.update(lorebook.id, lorebook));
    this.toasts.info('Lorebook saved');
  }

  protected async delete(lorebook: Lorebook): Promise<void> {
    if (await this.dialogs.confirm(`Delete ${lorebook.name}?`, 'Delete')) {
      await this.api.lorebooks.delete(lorebook.id);
      this.edited.reset(null);
      await this.router.navigate(['/lorebooks']);
    }
  }
}
