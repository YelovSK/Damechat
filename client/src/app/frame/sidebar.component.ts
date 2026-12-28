import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { Component, inject } from '@angular/core';
import { type IsActiveMatchOptions, RouterLink, RouterLinkActive } from '@angular/router';
import { ChatActions } from '@app/state/chat-actions';
import { ChatList } from '@app/state/chat-list';
import { ChatSession } from '@app/state/chat-session';

@Component({
  selector: 'app-sidebar',
  imports: [CdkMenu, CdkMenuItem, CdkMenuTrigger, RouterLink, RouterLinkActive],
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
}
