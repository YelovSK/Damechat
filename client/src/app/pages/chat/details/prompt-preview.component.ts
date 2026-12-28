import { Component, effect, inject, linkedSignal } from '@angular/core';
import { ChatApi } from '@app/api/chat.api';
import type { Prompt } from '@app/api/models';
import { ChatSession } from '@app/state/chat-session';
import { ModelSelection } from '@app/state/model-selection';
import { PanelComponent } from '@app/ui/panel.component';

/** What the model would be sent next. */
@Component({
  selector: 'app-prompt-preview',
  imports: [PanelComponent],
  template: `
    @if (models.active().length === 0) {
      <p class="text-dim">Pick a model to see its prompt.</p>
    } @else if (prompt(); as prompt) {
      <div class="grid gap-2">
        <p class="text-dim">About {{ prompt.tokens }} tokens for {{ models.active()[0].name }}.</p>
        @if (prompt.droppedMessages > 0) {
          <p class="text-error">{{ prompt.droppedMessages }} old messages don't fit and are left out.</p>
        }
        @for (block of prompt.blocks; track block.name) {
          <app-panel [heading]="block.name" [note]="block.tokens + ' tokens'" [open]="false">
            <div class="wrap-anywhere whitespace-pre-wrap">{{ block.content }}</div>
          </app-panel>
        }
        <app-panel heading="Exactly what is sent" [note]="prompt.messages.length + ' messages'" [open]="false">
          @for (message of prompt.messages; track $index) {
            <h3 class="category not-first:mt-3">{{ message.role }}</h3>
            <div class="wrap-anywhere whitespace-pre-wrap">{{ message.content }}</div>
          }
        </app-panel>
      </div>
    }
  `,
})
export class PromptPreviewComponent {
  private readonly api = inject(ChatApi);
  private readonly session = inject(ChatSession);
  protected readonly models = inject(ModelSelection);
  protected readonly prompt = linkedSignal<number | null, Prompt | null>({ source: this.session.branchId, computation: () => null });

  constructor() {
    effect((onCleanup) => {
      const branchId = this.session.branchId();
      const profile = this.models.active().at(0);
      const { messages } = this.session.history();
      this.session.chat(); // Its persona and preset are part of the prompt.
      if (branchId === null || !profile || messages.at(-1)?.status === 'generating') {
        return;
      }

      let isOutdated = false;
      onCleanup(() => (isOutdated = true));
      void this.api.previewPrompt(branchId, profile.id).then((prompt) => {
        if (!isOutdated) {
          this.prompt.set(prompt);
        }
      });
    });
  }
}
