import { Component, inject, input, signal } from '@angular/core';
import { LibraryApi } from '@app/api/library.api';
import type { Chat, Persona } from '@app/api/models';
import { ChatBranchesComponent } from '@app/pages/chats/chat-branches.component';
import { ChatActions } from '@app/state/chat-actions';
import { ChatSession } from '@app/state/chat-session';
import { PanelComponent } from '@app/ui/panel.component';
import { TabDirective, TabsComponent } from '@app/ui/tabs.component';
import { CharacterInfoComponent } from './character-info.component';
import { ChatSetupComponent } from './chat-setup.component';
import { PromptPreviewComponent } from './prompt-preview.component';
import { SummariesComponent } from './summaries.component';

@Component({
  selector: 'app-chat-details',
  imports: [CharacterInfoComponent, ChatBranchesComponent, ChatSetupComponent, PanelComponent, PromptPreviewComponent, SummariesComponent, TabDirective, TabsComponent],
  host: { class: 'flex flex-col' },
  template: `
    <app-tabs class="flex-1">
      <ng-template appTab="Chat">
        <div class="grid gap-3">
          <div class="flex items-baseline gap-2">
            <h2 class="min-w-0 flex-1 wrap-anywhere">{{ chat().title ?? 'New chat' }}</h2>
            <button type="button" class="action" (click)="actions.rename(chat())">rename</button>
          </div>
          @if (chat().branches.length > 1) {
            <app-panel heading="Branches" [note]="'' + chat().branches.length" rememberAs="chat.branches">
              <app-chat-branches [chat]="chat()" [current]="session.branchId()" />
            </app-panel>
          }
          <app-chat-setup
            [personas]="personas()"
            [personaId]="chat().persona?.id ?? null"
            [presetId]="chat().presetId"
            (personaIdChange)="session.setPersona($event)"
            (presetIdChange)="session.setPreset($event)"
          />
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
