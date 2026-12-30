import { Component, computed, inject, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Library } from '@app/state/library';
import { PanelComponent } from '@app/ui/panel.component';
import { ModelPickerComponent } from './model-picker.component';

/** Who takes part in a chat, and with which preset. */
@Component({
  selector: 'app-chat-setup',
  imports: [FormsModule, ModelPickerComponent, PanelComponent],
  host: { class: 'grid grid-cols-1 gap-3' },
  template: `
    <app-panel heading="Reply with"><app-model-picker /></app-panel>
    <app-panel heading="You play as">
      <select class="input" aria-label="Persona" [(ngModel)]="personaId">
        <option [ngValue]="null">Nobody in particular</option>
        @for (persona of library.personas(); track persona.id) {
          <option [ngValue]="persona.id">{{ persona.name }}</option>
        }
      </select>
    </app-panel>
    <app-panel heading="Preset">
      <select class="input" aria-label="Preset" [(ngModel)]="presetId">
        <option [ngValue]="null">Default@if (defaultPreset(); as preset) { ({{ preset.name }})}</option>
        @for (preset of library.presets(); track preset.id) {
          <option [ngValue]="preset.id">{{ preset.name }}</option>
        }
      </select>
    </app-panel>
  `,
})
export class ChatSetupComponent {
  protected readonly library = inject(Library);

  readonly personaId = model.required<number | null>();
  readonly presetId = model.required<number | null>();

  protected readonly defaultPreset = computed(() => this.library.presets().find((preset) => preset.isDefault));
}
