import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { ChatListItem } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';

@Component({
  selector: 'app-branch-tree',
  imports: [CdkMenu, CdkMenuItem, CdkMenuTrigger, NgTemplateOutlet, RouterLink],
  host: { class: 'block pb-1' },
  templateUrl: './branch-tree.component.html',
})
export class BranchTreeComponent {
  protected readonly actions = inject(ChatActions);

  readonly chat = input.required<ChatListItem>();
  /** The id of the open branch. */
  readonly current = input.required<number | null>();

  protected readonly childrenByParent = computed(() => Map.groupBy(this.chat().branches, (branch) => branch.parentBranchId));
}
