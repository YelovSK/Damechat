import { CdkTrapFocus } from '@angular/cdk/a11y';
import { NgTemplateOutlet } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { LoginStatus } from './api/login-status';
import { Layout } from './frame/layout';
import { LoginComponent } from './frame/login.component';
import { SidebarComponent } from './frame/sidebar.component';
import { StatusBarComponent } from './frame/status-bar.component';
import { SwipeDirective } from './frame/swipe.directive';
import { ChatList } from './state/chat-list';
import { Library } from './state/library';
import { ToastsComponent } from './ui/toasts';

@Component({
  selector: 'app-root',
  imports: [CdkTrapFocus, LoginComponent, NgTemplateOutlet, RouterOutlet, SidebarComponent, StatusBarComponent, ToastsComponent],
  hostDirectives: [SwipeDirective],
  host: { class: 'flex h-dvh flex-col', '(document:keydown.escape)': 'layout.closeDrawer()' },
  templateUrl: './app.component.html',
})
export class AppComponent {
  protected readonly layout = inject(Layout);
  protected readonly login = inject(LoginStatus);

  constructor() {
    void inject(ChatList).load();
    void inject(Library).load();
  }
}
