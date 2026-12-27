import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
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
    { path: '/lorebooks', label: 'Lorebooks' },
    { path: '/settings', label: 'Settings' },
  ];

  constructor() {
    void this.list.load();
  }
}
