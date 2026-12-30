import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { LorebookListItem } from '@app/api/models';
import { Dialogs } from '@app/ui/dialogs';

@Component({
  selector: 'app-lorebooks',
  imports: [RouterLink],
  template: `
    <div class="page">
      <div><button type="button" class="button-primary" (click)="create()">New lorebook</button></div>
      <ul class="border-t border-line">
        @for (lorebook of lorebooks() ?? []; track lorebook.id) {
          <li class="relative flex items-baseline gap-3 border-b border-line py-1.5 pointer-coarse:py-3">
            <a class="link stretched-link min-w-0 flex-1 truncate" [routerLink]="['/lorebooks', lorebook.id]">{{ lorebook.name }}</a>
            <span class="text-xs text-dim">{{ lorebook.entryCount }} entries</span>
          </li>
        } @empty {
          @if (lorebooks() !== null) {
            <li class="py-1.5 text-dim">No lorebooks yet.</li>
          }
        }
      </ul>
    </div>
  `,
})
export class LorebooksComponent {
  private readonly api = inject(LibraryApi);
  private readonly dialogs = inject(Dialogs);
  private readonly router = inject(Router);
  protected readonly lorebooks = signal<LorebookListItem[] | null>(null);

  constructor() {
    void this.api.lorebooks.list().then((lorebooks) => this.lorebooks.set(lorebooks));
  }

  protected async create(): Promise<void> {
    const name = await this.dialogs.prompt('Lorebook name', 'Create');
    if (name) {
      const lorebook = await this.api.lorebooks.create({ name, entries: [] });
      await this.router.navigate(['/lorebooks', lorebook.id]);
    }
  }
}
