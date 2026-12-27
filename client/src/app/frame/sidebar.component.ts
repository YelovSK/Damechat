import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { Component, inject, signal } from '@angular/core';
import { type IsActiveMatchOptions, RouterLink, RouterLinkActive } from '@angular/router';
import type { ChatListItem } from '@app/api/models';
import { ChatActions } from '@app/state/chat-actions';
import { ChatList } from '@app/state/chat-list';
import { ChatSession } from '@app/state/chat-session';
import { BranchTreeComponent } from './branch-tree.component';

@Component({
  selector: 'app-sidebar',
  imports: [BranchTreeComponent, CdkMenu, CdkMenuItem, CdkMenuTrigger, RouterLink, RouterLinkActive],
  host: { class: 'flex flex-col' },
  templateUrl: './sidebar.component.html',
})
export class SidebarComponent {
  protected readonly list = inject(ChatList);
  protected readonly session = inject(ChatSession);
  protected readonly actions = inject(ChatActions);

  protected readonly pages = [
    { path: '/chats', label: 'Chats' },
    { path: '/characters', label: 'Characters' },
    { path: '/lorebooks', label: 'Lore' },
    { path: '/stats', label: 'Stats' },
    { path: '/settings', label: 'Settings' },
  ];

  /** Leaves out what is below a page, such as an open chat, but not a page with a search. */
  protected readonly isOnPage: IsActiveMatchOptions = { paths: 'exact', queryParams: 'ignored', matrixParams: 'ignored', fragment: 'ignored' };

  /** Chats whose branches the user showed or hid, by id. */
  private readonly toggled = signal<ReadonlyMap<number, boolean>>(new Map());

  /** Only the open chat shows its branches by itself. */
  protected isExpanded(chat: ChatListItem): boolean {
    return this.toggled().get(chat.id) ?? chat.id === this.session.chat()?.id;
  }

  protected toggle(chat: ChatListItem): void {
    this.toggled.update((toggled) => new Map(toggled).set(chat.id, !this.isExpanded(chat)));
  }
}
