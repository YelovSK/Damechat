import { CdkTrapFocus } from '@angular/cdk/a11y';
import { NgTemplateOutlet } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Layout } from './frame/layout';
import { SidebarComponent } from './frame/sidebar.component';
import { StatusBarComponent } from './frame/status-bar.component';
import { ChatList } from './state/chat-list';
import { ToastsComponent } from './ui/toasts';

@Component({
  selector: 'app-root',
  imports: [CdkTrapFocus, NgTemplateOutlet, RouterOutlet, SidebarComponent, StatusBarComponent, ToastsComponent],
  host: { class: 'flex h-dvh flex-col', '(document:keydown.escape)': 'layout.closeDrawer()' },
  templateUrl: './app.component.html',
})
export class AppComponent {
  protected readonly layout = inject(Layout);

  constructor() {
    void inject(ChatList).load();
  }
}
