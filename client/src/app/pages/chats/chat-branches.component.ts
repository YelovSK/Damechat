import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { BranchListItem } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';
import { PreloadChatDirective } from '@app/state/preload-chat.directive';

interface ChatWithBranches {
  id: number;
  branches: readonly BranchListItem[];
}

/** The branches of a chat as a tree, each with its latest message underneath. */
@Component({
  selector: 'app-chat-branches',
  imports: [CdkMenu, CdkMenuItem, CdkMenuTrigger, DatePipe, NgTemplateOutlet, PreloadChatDirective, RouterLink],
  host: { class: 'block text-xs @container' },
  // Lines that lead from a branch to those that split off from it.
  styles: `
    .child {
      position: relative;
      padding-left: 1rem;
    }

    .child::before {
      content: '';
      position: absolute;
      left: 0.2rem;
      top: 0;
      width: 0.65rem;
      height: 0.8125rem;
      border: solid var(--color-line-strong);
      border-width: 0 0 1px 1px;
    }

    @media (pointer: coarse) {
      .child::before {
        height: 0.9375rem;
      }
    }

    .child:not(:last-child)::after {
      content: '';
      position: absolute;
      left: 0.2rem;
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
            <div class="group/branch relative py-1 pointer-coarse:py-1.5">
              <div class="flex items-baseline gap-2">
                <a
                  class="stretched-link min-w-0 truncate font-bold hover:underline"
                  [class]="branch.id === current() ? 'text-accent' : 'text-bright'"
                  [routerLink]="['/chats', chat().id, branch.id]"
                  [appPreloadChat]="chat().id"
                  [appPreloadBranch]="branch.id"
                  [title]="branch.name ?? 'New branch'"
                  [attr.aria-current]="branch.id === current() ? 'page' : null"
                  >{{ branch.name ?? 'New branch' }}</a
                >
                @if (current() === null && branch.id === latestId()) {
                  <span class="tag shrink-0">latest</span>
                }
                <span class="hidden shrink-0 gap-2 opacity-0 group-focus-within/branch:opacity-100 group-hover/branch:opacity-100 @lg:flex pointer-coarse:hidden">
                  <button type="button" class="action" (click)="actions.renameBranch(branch)">rename</button>
                  @if (chat().branches.length > 1) {
                    <button type="button" class="action" (click)="actions.deleteBranch(chat(), branch)">delete</button>
                  }
                </span>
                <span class="ml-auto flex shrink-0 gap-[1ch] text-dim">
                  {{ branch.messageCount }} {{ branch.messageCount === 1 ? 'msg' : 'msgs' }}
                  @if (branch.parentBranchId !== null) {
                    <span class="@max-[20rem]:hidden" [title]="'Splits off after message #' + branch.forkPosition">· {{ branch.messageCount - branch.forkPosition }} new</span>
                  }
                </span>
                <span class="hidden shrink-0 text-dim @lg:inline" [title]="branch.updatedAt | date: 'yyyy-MM-dd HH:mm'">· {{ branch.updatedAt | date: 'yyyy-MM-dd' }}</span>
                <button
                  type="button"
                  class="relative -my-1.5 -mr-2 shrink-0 px-2 py-1.5 text-dim pointer-coarse:-my-3 pointer-coarse:-mr-3 pointer-coarse:py-3 pointer-coarse:pr-3 pointer-coarse:pl-5 opacity-0 hover:text-bright group-focus-within/branch:opacity-100 group-hover/branch:opacity-100 aria-expanded:opacity-100 @lg:pointer-fine:hidden pointer-coarse:opacity-100"
                  [attr.aria-label]="'Options for ' + (branch.name ?? 'New branch')"
                  [cdkMenuTriggerFor]="menu"
                >⋯</button>
                <ng-template #menu>
                  <div class="menu" cdkMenu>
                    <button type="button" class="menu-item" cdkMenuItem (cdkMenuItemTriggered)="actions.renameBranch(branch)">Rename</button>
                    @if (chat().branches.length > 1) {
                      <button type="button" class="menu-item" cdkMenuItem (cdkMenuItemTriggered)="actions.deleteBranch(chat(), branch)">Delete</button>
                    }
                  </div>
                </ng-template>
              </div>
              @if (branch.preview) {
                <a
                  class="block truncate hover:text-bright"
                  [routerLink]="['/chats', chat().id, branch.id]"
                  [appPreloadChat]="chat().id"
                  [appPreloadBranch]="branch.id"
                  [title]="branch.preview"
                  tabindex="-1"
                  >{{ branch.preview }}</a
                >
              }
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
  protected readonly actions = inject(ChatActions);

  readonly chat = input.required<ChatWithBranches>();
  /** The open branch. When omitted, the most recently updated branch is marked instead. */
  readonly current = input<number | null>(null);

  protected readonly childrenByParent = computed(() => Map.groupBy(this.chat().branches, (branch) => branch.parentBranchId));
  protected readonly latestId = computed(() => {
    const branches = this.chat().branches;
    return branches.length > 0 ? branches.reduce((latest, branch) => (branch.updatedAt > latest.updatedAt ? branch : latest)).id : null;
  });
}
