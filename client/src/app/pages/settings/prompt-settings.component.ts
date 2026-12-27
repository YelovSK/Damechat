import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Settings } from '@app/api/models';
import { Toasts } from '@app/ui/toasts';
import { SettingsStore } from './settings.store';

@Component({
  selector: 'app-prompt-settings',
  imports: [FormsModule],
  templateUrl: './prompt-settings.component.html',
})
export class PromptSettingsComponent {
  private readonly api = inject(LibraryApi);
  private readonly toasts = inject(Toasts);
  protected readonly store = inject(SettingsStore);
  protected readonly settings = signal<Settings | null>(null);

  constructor() {
    void this.api.getSettings().then((settings) => this.settings.set(settings));
  }

  protected async save(settings: Settings): Promise<void> {
    this.settings.set(await this.api.updateSettings(settings));
    this.toasts.info('Settings saved');
  }
}
