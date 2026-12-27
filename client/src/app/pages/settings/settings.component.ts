import { Component, inject } from '@angular/core';
import { PanelComponent } from '@app/ui/panel.component';
import { ConnectionsComponent } from './connections.component';
import { ModelProfilesComponent } from './model-profiles.component';
import { PersonasComponent } from './personas.component';
import { PresetsComponent } from './presets.component';
import { PromptSettingsComponent } from './prompt-settings.component';
import { SettingsStore } from './settings.store';

@Component({
  selector: 'app-settings',
  imports: [ConnectionsComponent, ModelProfilesComponent, PanelComponent, PersonasComponent, PresetsComponent, PromptSettingsComponent],
  providers: [SettingsStore],
  template: `
    <div class="page">
      <app-panel heading="Connections"><app-connections /></app-panel>
      <app-panel heading="Models"><app-model-profiles /></app-panel>
      <app-panel heading="Personas"><app-personas /></app-panel>
      <app-panel heading="Presets"><app-presets /></app-panel>
      <app-panel heading="Defaults and prompt"><app-prompt-settings /></app-panel>
    </div>
  `,
})
export class SettingsComponent {
  constructor() {
    void inject(SettingsStore).load();
  }
}
