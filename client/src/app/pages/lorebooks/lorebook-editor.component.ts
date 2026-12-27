import { Component, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { LoreEntry, Lorebook } from '@app/api/models';

@Component({
  selector: 'app-lorebook-editor',
  imports: [FormsModule],
  templateUrl: './lorebook-editor.component.html',
})
export class LorebookEditorComponent {
  private readonly api = inject(LibraryApi);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  protected readonly lorebook = signal<Lorebook | null>(null);

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.api.lorebooks.get(id).then((lorebook) => this.lorebook.set(lorebook)));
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
    this.lorebook.set(await this.api.lorebooks.update(lorebook.id, lorebook));
  }

  protected async delete(lorebook: Lorebook): Promise<void> {
    if (confirm(`Delete ${lorebook.name}?`)) {
      await this.api.lorebooks.delete(lorebook.id);
      await this.router.navigate(['/lorebooks']);
    }
  }
}
