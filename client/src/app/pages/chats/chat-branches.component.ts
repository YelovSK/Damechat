import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { ChatListItem } from '@app/api/models';

/** The branches of a chat as a tree, with what sets them apart in columns next to it. */
@Component({
  selector: 'app-chat-branches',
  imports: [DatePipe, NgTemplateOutlet, RouterLink],
  host: { class: 'block text-xs' },
  // Lines that lead from a branch to those that split off from it.
  styles: `
    .child {
      position: relative;
      padding-left: 1.25rem;
    }

    .child::before {
      content: '';
      position: absolute;
      left: 0.25rem;
      top: 0;
      width: 0.75rem;
      height: 0.75rem;
      border: solid var(--color-line-strong);
      border-width: 0 0 1px 1px;
    }

    @media (pointer: coarse) {
      .child::before {
        height: 1.125rem;
      }
    }

    .child:not(:last-child)::after {
      content: '';
      position: absolute;
      left: 0.25rem;
      top: 0;
      bottom: 0;
      border-left: 1px solid var(--color-line-strong);
    }
  `,
  template: `
    <ng-container [ngTemplateOutlet]="level" [ngTemplateOutletContext]="{ $implicit: childrenByParent().get(null) }" />

    <ng-template #level let-branches>
      <ul>
        @for (branch of branches; track branch.id) {
          <li [class.child]="branch.parentBranchId">
            <div class="flex items-baseline gap-3 py-0.5 text-dim pointer-coarse:py-2">
              <a class="min-w-0 truncate text-text sm:max-w-1/2 sm:shrink-0 hover:text-bright hover:underline" [routerLink]="['/chats', chat().id, branch.id]" [title]="branch.name ?? 'New branch'">{{
                branch.name ?? 'New branch'
              }}</a>
              @if (branch.parentBranchId) {
                <span class="shrink-0 max-sm:hidden" [title]="'Splits off after message ' + branch.forkPosition">from #{{ branch.forkPosition }}</span>
              }
              <span class="min-w-0 flex-1 truncate max-sm:hidden">{{ branch.preview }}</span>
              <span class="ml-auto shrink-0">{{ branch.messageCount }} {{ branch.messageCount === 1 ? 'message' : 'messages' }}</span>
              <span class="shrink-0 max-sm:hidden" [title]="branch.updatedAt | date: 'yyyy-MM-dd HH:mm'">{{ branch.updatedAt | date: 'yyyy-MM-dd' }}</span>
            </div>
            @if (childrenByParent().get(branch.id); as children) {
              <ng-container [ngTemplateOutlet]="level" [ngTemplateOutletContext]="{ $implicit: children }" />
            }
          </li>
        }
      </ul>
    </ng-template>
  `,
})
export class ChatBranchesComponent {
  readonly chat = input.required<ChatListItem>();
  protected readonly childrenByParent = computed(() => Map.groupBy(this.chat().branches, (branch) => branch.parentBranchId));
}
