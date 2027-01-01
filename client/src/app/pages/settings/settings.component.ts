import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { LoginApi } from '@app/api/login.api';
import { ChatList } from '@app/state/chat-list';
import { Library } from '@app/state/library';
import { PanelComponent } from '@app/ui/panel.component';
import { ConnectionsComponent } from './connections.component';
import { ModelProfilesComponent } from './model-profiles.component';
import { PersonasComponent } from './personas.component';
import { PresetsComponent } from './presets.component';
import { PromptSettingsComponent } from './prompt-settings.component';

@Component({
  selector: 'app-settings',
  imports: [ConnectionsComponent, ModelProfilesComponent, PanelComponent, PersonasComponent, PresetsComponent, PromptSettingsComponent],
  template: `
    <div class="page">
      <app-panel heading="Connections"><app-connections /></app-panel>
      <app-panel heading="Models"><app-model-profiles /></app-panel>
      <app-panel heading="Personas"><app-personas /></app-panel>
      <app-panel heading="Presets"><app-presets /></app-panel>
      <app-panel heading="Summaries and lore"><app-prompt-settings /></app-panel>
      @if (canLogOut()) {
        <button type="button" class="button justify-self-start" (click)="logOut()">Log out</button>
      }
      <a class="action justify-self-start" href="https://github.com/YelovSK/Damechat" target="_blank" rel="noreferrer">github</a>
    </div>
  `,
})
export class SettingsComponent {
  private readonly login = inject(LoginApi);
  private readonly chats = inject(ChatList);
  protected readonly canLogOut = signal(false);

  constructor() {
    // Another device may have changed something. When the app starts on this page, it has only just asked.
    if (inject(Router).navigated) {
      void inject(Library).load();
    }
    void this.login.isRequired().then((isRequired) => this.canLogOut.set(isRequired));
  }

  protected async logOut(): Promise<void> {
    await this.login.logOut();
    this.chats.forget();
    location.reload();
  }
}
