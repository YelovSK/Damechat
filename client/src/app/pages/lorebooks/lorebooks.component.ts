import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LibraryApi } from '@app/api/library.api';
import type { LorebookListItem } from '@app/api/models';

@Component({
  selector: 'app-lorebooks',
  imports: [RouterLink],
  template: `
    <div class="page">
      <button type="button" (click)="create()">New lorebook</button>
      <ul>
        @for (lorebook of lorebooks(); track lorebook.id) {
          <li>
            <a [routerLink]="['/lorebooks', lorebook.id]">{{ lorebook.name }}</a>
            <small> {{ lorebook.entryCount }} entries</small>
          </li>
        }
      </ul>
    </div>
  `,
})
export class LorebooksComponent {
  private readonly api = inject(LibraryApi);
  private readonly router = inject(Router);
  protected readonly lorebooks = signal<LorebookListItem[]>([]);

  constructor() {
    void this.api.lorebooks.list().then((lorebooks) => this.lorebooks.set(lorebooks));
  }

  protected async create(): Promise<void> {
    const name = prompt('Lorebook name');
    if (name) {
      const lorebook = await this.api.lorebooks.create({ name, entries: [] });
      await this.router.navigate(['/lorebooks', lorebook.id]);
    }
  }
}
