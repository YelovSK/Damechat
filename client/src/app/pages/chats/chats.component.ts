import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChatActions } from '@app/state/chat-actions';
import { ChatList } from '@app/state/chat-list';
import { AvatarComponent } from '@app/ui/avatar.component';
import { matches } from '@app/ui/matches';
import { ChatBranchesComponent } from './chat-branches.component';

@Component({
  selector: 'app-chats',
  imports: [AvatarComponent, ChatBranchesComponent, DatePipe, RouterLink],
  templateUrl: './chats.component.html',
})
export class ChatsComponent {
  protected readonly actions = inject(ChatActions);
  protected readonly list = inject(ChatList);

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
}
