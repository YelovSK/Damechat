import { Component, computed, inject, input, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Persona, Preset } from '@app/api/models';
import { PanelComponent } from '@app/ui/panel.component';
import { ModelPickerComponent } from './model-picker.component';

/** Who takes part in a chat, and with which preset. */
@Component({
  selector: 'app-chat-setup',
  imports: [FormsModule, ModelPickerComponent, PanelComponent],
  host: { class: 'grid gap-3' },
  template: `
    <app-panel heading="Reply with"><app-model-picker /></app-panel>
    <app-panel heading="You play as">
      <select class="input" aria-label="Persona" [(ngModel)]="personaId">
        <option [ngValue]="null">Nobody in particular</option>
        @for (persona of personas(); track persona.id) {
          <option [ngValue]="persona.id">{{ persona.name }}</option>
        }
      </select>
    </app-panel>
    <app-panel heading="Preset">
      <select class="input" aria-label="Preset" [(ngModel)]="presetId">
        <option [ngValue]="null">Default@if (defaultPreset(); as preset) { ({{ preset.name }})}</option>
        @for (preset of presets(); track preset.id) {
          <option [ngValue]="preset.id">{{ preset.name }}</option>
        }
      </select>
    </app-panel>
  `,
})
export class ChatSetupComponent {
  readonly personas = input.required<Persona[]>();
  readonly personaId = model.required<number | null>();
  readonly presetId = model.required<number | null>();

  protected readonly presets = signal<Preset[]>([]);
  protected readonly defaultPreset = computed(() => this.presets().find((preset) => preset.isDefault));

  constructor() {
    void inject(LibraryApi)
      .presets.list()
      .then((presets) => this.presets.set(presets));
  }
}
