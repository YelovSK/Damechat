import { DecimalPipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { ChatList } from '@app/state/chat-list';
import { ChatSession } from '@app/state/chat-session';
import { ModelSelection } from '@app/state/model-selection';
import { ActiveModelsComponent } from '@app/ui/active-models.component';
import { CompactNumberPipe } from '@app/ui/compact-number.pipe';
import { Layout } from './layout';

@Component({
  selector: 'app-status-bar',
  imports: [ActiveModelsComponent, CompactNumberPipe, DecimalPipe],
  host: { class: 'flex items-center gap-4 overflow-hidden border-t border-line bg-surface px-3 py-1 text-xs whitespace-nowrap text-dim' },
  templateUrl: './status-bar.component.html',
})
export class StatusBarComponent {
  protected readonly layout = inject(Layout);
  protected readonly list = inject(ChatList);
  protected readonly models = inject(ModelSelection);
  protected readonly session = inject(ChatSession);

  /** How full the smallest context is, since that model starts forgetting first. */
  protected readonly context = computed(() => {
    const sizes = this.models.active().map((profile) => profile.contextTokens);
    const used = this.session.contextTokens();
    if (sizes.length === 0 || used === null) {
      return null;
    }

    const size = Math.min(...sizes);
    return { size, used, percent: Math.min(100, (used / size) * 100) };
  });
}
