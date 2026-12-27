import { Component, computed, effect, inject, input, linkedSignal, signal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import { LibraryApi } from '@app/api/library.api';
import type { Message, NewChat, Persona } from '@app/api/models';
import { DetailsDirective } from '@app/frame/details.directive';
import { ChatActions } from '@app/state/chat-actions';
import { ModelSelection } from '@app/state/model-selection';
import { TabDirective, TabsComponent } from '@app/ui/tabs.component';
import { ChatViewComponent } from './chat-view.component';
import { CharacterInfoComponent } from './details/character-info.component';
import { ChatSetupComponent } from './details/chat-setup.component';

/** A chat that doesn't exist yet. Sending the first message creates it. */
@Component({
  selector: 'app-new-chat',
  imports: [CharacterInfoComponent, ChatSetupComponent, ChatViewComponent, DetailsDirective, TabDirective, TabsComponent],
  template: `
    @if (chat(); as chat) {
      <app-chat-view
        [messages]="messages()"
        [character]="chat.character"
        [persona]="persona()"
        [isSaved]="false"
        [(draft)]="draft"
        (swipe)="greeting.set($event)"
        (send)="start($event)"
      />

      <ng-template appDetails>
        <app-tabs class="min-h-0 flex-1">
          <ng-template appTab="Chat">
            <h2 class="mb-3">New chat</h2>
            <app-chat-setup [personas]="personas() ?? []" [(personaId)]="personaId" [(presetId)]="presetId" />
          </ng-template>
          <ng-template appTab="Character"><app-character-info [characterId]="chat.character.id" /></ng-template>
        </app-tabs>
      </ng-template>
    }
  `,
})
export class NewChatComponent {
  private readonly actions = inject(ChatActions);
  private readonly models = inject(ModelSelection);

  /** The character's. */
  readonly id = input.required<string>();

  /** Null until loaded. */
  protected readonly personas = signal<Persona[] | null>(null);
  protected readonly personaId = linkedSignal(() => this.personas()?.find((persona) => persona.isDefault)?.id ?? null);
  protected readonly persona = computed(() => this.personas()?.find((persona) => persona.id === this.personaId()) ?? null);
  protected readonly presetId = signal<number | null>(null);

  protected readonly chat = signal<NewChat | null>(null);
  protected readonly greeting = linkedSignal({ source: this.id, computation: () => 0 });
  protected readonly draft = linkedSignal({ source: this.id, computation: () => '' });

  /** The greeting, with its index as its id. */
  protected readonly messages = computed<Message[]>(() => {
    const greetings = this.chat()?.greetings ?? [];
    const id = this.greeting();
    return greetings.length === 0
      ? []
      : [{ id, role: 'assistant', content: greetings[id], status: 'complete', generation: null, alternates: [...greetings.keys()], createdAt: '' }];
  });

  private isStarting = false;

  constructor() {
    const api = inject(ChatApi);
    void inject(LibraryApi)
      .personas.list()
      .then((personas) => this.personas.set(personas));

    effect((onCleanup) => {
      const characterId = Number(this.id());
      const personaId = this.personaId();
      if (this.personas() === null) {
        return;
      }

      let isOutdated = false;
      onCleanup(() => (isOutdated = true));
      void api.getNew(characterId, personaId).then((chat) => {
        if (!isOutdated) {
          this.chat.set(chat);
        }
      });
    });
  }

  protected async start(content: string): Promise<void> {
    if (this.isStarting) {
      return;
    }

    this.isStarting = true;
    try {
      await this.actions.start({
        characterId: this.chat()!.character.id,
        greeting: this.greeting(),
        personaId: this.personaId(),
        presetId: this.presetId(),
        content,
        modelProfileIds: this.models.pickedIds(),
      });
    } finally {
      this.isStarting = false;
    }
  }
}
