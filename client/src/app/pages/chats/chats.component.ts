import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ChatActions } from '@app/state/chat-actions';
import { ChatList } from '@app/state/chat-list';
import { PreloadChatDirective } from '@app/state/preload-chat.directive';
import { AvatarComponent, CHARACTER_AVATAR } from '@app/ui/avatar.component';
import { matches } from '@app/ui/matches';
import { ChatBranchesComponent } from './chat-branches.component';

@Component({
  selector: 'app-chats',
  imports: [AvatarComponent, ChatBranchesComponent, DatePipe, PreloadChatDirective, RouterLink],
  templateUrl: './chats.component.html',
})
export class ChatsComponent {
  private readonly router = inject(Router);
  protected readonly actions = inject(ChatActions);
  protected readonly list = inject(ChatList);
  protected readonly avatar = CHARACTER_AVATAR;

  /** A search to start with, from the address. */
  readonly q = input<string>();

  protected readonly query = linkedSignal(() => this.q() ?? '');
  protected readonly found = computed(() =>
    this.list
      .byCharacter()
      .map((chats) =>
        chats.filter((chat) => matches(this.query(), [chat.character.name, chat.title, ...chat.branches.map((branch) => branch.name)])),
      )
      .filter((chats) => chats.length > 0),
  );

  constructor() {
    // The previews change with every reply. When the app starts on this page, it has only just asked for the list.
    if (this.router.navigated) {
      void this.list.load();
    }
  }

  /** Puts the search into the address, so that it's still there after coming back from a chat. */
  protected keepQuery(): void {
    void this.router.navigate([], { queryParams: { q: this.query() || null }, replaceUrl: true, scroll: 'manual' });
  }
}
