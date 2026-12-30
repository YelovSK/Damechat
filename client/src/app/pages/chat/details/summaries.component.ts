import { Component, computed, inject } from '@angular/core';
import type { Summary } from '@app/api/models';
import { ChatSession } from '@app/state/chat-session';
import { Dialogs } from '@app/ui/dialogs';
import { PanelComponent } from '@app/ui/panel.component';
import { Toasts } from '@app/ui/toasts';

@Component({
  selector: 'app-summaries',
  imports: [PanelComponent],
  template: `
    <div class="grid grid-cols-1 gap-3">
      @for (summary of summaries(); track summary.id) {
        <app-panel [heading]="$first ? 'In use' : 'Replaced'" [note]="'up to #' + summary.position" [open]="$first">
          <textarea #text class="input field-sizing-content min-h-32" aria-label="Summary" [value]="summary.content"></textarea>
          <div class="mt-2 flex gap-3">
            <button type="button" class="action" (click)="save(summary, text.value)">save</button>
            <button type="button" class="action" (click)="delete(summary)">delete</button>
          </div>
        </app-panel>
      } @empty {
        <p class="text-dim">Nothing summarized yet. That happens by itself once the chat gets long.</p>
      }
    </div>
  `,
})
export class SummariesComponent {
  private readonly dialogs = inject(Dialogs);
  private readonly session = inject(ChatSession);
  private readonly toasts = inject(Toasts);

  /** Newest first, which is the only one that is sent. */
  protected readonly summaries = computed(() => {
    const { messages, summaries } = this.session.history();
    return summaries
      .map((summary) => ({ ...summary, position: messages.findIndex((message) => message.id === summary.messageId) + 1 }))
      .reverse();
  });

  protected async save(summary: Summary, content: string): Promise<void> {
    await this.session.editSummary(summary.id, content);
    this.toasts.info('Summary saved');
  }

  protected async delete(summary: Summary): Promise<void> {
    if (await this.dialogs.confirm('Delete this summary? The messages it covers are sent in full again, or as the summary before it.', 'Delete')) {
      await this.session.deleteSummary(summary.id);
    }
  }
}
