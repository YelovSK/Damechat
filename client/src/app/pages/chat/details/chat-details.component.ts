import { Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LibraryApi } from '@app/api/library.api';
import type { Chat, Persona } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';
import { ChatSession } from '@app/state/chat-session';
import { PanelComponent } from '@app/ui/panel.component';
import { TabDirective, TabsComponent } from '@app/ui/tabs.component';
import { CharacterInfoComponent } from './character-info.component';
import { ModelPickerComponent } from './model-picker.component';
import { PromptPreviewComponent } from './prompt-preview.component';
import { SummariesComponent } from './summaries.component';

@Component({
  selector: 'app-chat-details',
  imports: [
    CharacterInfoComponent,
    FormsModule,
    ModelPickerComponent,
    PanelComponent,
    PromptPreviewComponent,
    SummariesComponent,
    TabDirective,
    TabsComponent,
  ],
  host: { class: 'flex flex-col' },
  template: `
    <app-tabs class="flex-1">
      <ng-template appTab="Chat">
        <div class="grid gap-3">
          <div class="flex items-baseline gap-2">
            <h2 class="min-w-0 flex-1 wrap-anywhere">{{ chat().title ?? 'New chat' }}</h2>
            <button type="button" class="action" (click)="actions.rename(chat())">rename</button>
          </div>
          <app-panel heading="Reply with"><app-model-picker /></app-panel>
          <app-panel heading="You play as">
            <select class="input" aria-label="Persona" [ngModel]="chat().persona?.id ?? null" (ngModelChange)="session.setPersona($event)">
              <option [ngValue]="null">Nobody in particular</option>
              @for (persona of personas(); track persona.id) {
                <option [ngValue]="persona.id">{{ persona.name }}</option>
              }
            </select>
          </app-panel>
        </div>
      </ng-template>
      <ng-template appTab="Prompt"><app-prompt-preview /></ng-template>
      <ng-template appTab="Memory"><app-summaries /></ng-template>
      <ng-template appTab="Character"><app-character-info [characterId]="chat().character.id" /></ng-template>
    </app-tabs>
  `,
})
export class ChatDetailsComponent {
  protected readonly actions = inject(ChatActions);
  protected readonly session = inject(ChatSession);

  readonly chat = input.required<Chat>();
  protected readonly personas = signal<Persona[]>([]);

  constructor() {
    void inject(LibraryApi)
      .personas.list()
      .then((personas) => this.personas.set(personas));
  }
}
