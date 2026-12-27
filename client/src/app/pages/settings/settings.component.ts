import { Component, inject } from '@angular/core';
import { ConnectionsComponent } from './connections.component';
import { ModelProfilesComponent } from './model-profiles.component';
import { PersonasComponent } from './personas.component';
import { PromptSettingsComponent } from './prompt-settings.component';
import { SettingsStore } from './settings.store';

@Component({
  selector: 'app-settings',
  imports: [ConnectionsComponent, ModelProfilesComponent, PersonasComponent, PromptSettingsComponent],
  providers: [SettingsStore],
  template: `
    <div class="page">
      <h2>Connections</h2>
      <app-connections />
      <h2>Models</h2>
      <app-model-profiles />
      <h2>Personas</h2>
      <app-personas />
      <h2>Prompt and defaults</h2>
      <app-prompt-settings />
    </div>
  `,
})
export class SettingsComponent {
  constructor() {
    void inject(SettingsStore).load();
  }
}
