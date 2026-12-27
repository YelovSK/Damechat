import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChatActions } from '@app/state/chat-actions';
import { ChatList } from '@app/state/chat-list';

@Component({
  selector: 'app-chats',
  imports: [DatePipe, RouterLink],
  templateUrl: './chats.component.html',
})
export class ChatsComponent {
  protected readonly actions = inject(ChatActions);
  protected readonly list = inject(ChatList);
}
