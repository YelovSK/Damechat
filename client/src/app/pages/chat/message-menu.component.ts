import { CdkContextMenuTrigger, CdkMenu, CdkMenuItem } from '@angular/cdk/menu';
import { STANDARD_DROPDOWN_BELOW_POSITIONS } from '@angular/cdk/overlay';
import { Component, signal, viewChild } from '@angular/core';
import type { MessageComponent } from './message.component';

/** What can be done with a message, for touch screens. All messages share one, because long chats have a lot of them. */
@Component({
  selector: 'app-message-menu',
  imports: [CdkContextMenuTrigger, CdkMenu, CdkMenuItem],
  host: { class: 'hidden' },
  template: `
    <span [cdkContextMenuTriggerFor]="menu" [cdkContextMenuPosition]="positions" (cdkContextMenuClosed)="onClosed()"></span>
    <ng-template #menu>
      @if (message(); as message) {
        <div class="menu" cdkMenu>
          @if (!message.isPeeking()) {
            <button type="button" class="menu-item" cdkMenuItem (cdkMenuItemTriggered)="message.isEditing.set(true)">Edit</button>
          }
          <button type="button" class="menu-item" cdkMenuItem (cdkMenuItemTriggered)="message.branch.emit(message.shown().id)">Branch</button>
          @if (!message.isPeeking()) {
            <button type="button" class="menu-item" cdkMenuItem (cdkMenuItemTriggered)="message.delete.emit()">Delete</button>
          }
        </div>
      }
    </ng-template>
  `,
})
export class MessageMenuComponent {
  private readonly trigger = viewChild.required(CdkContextMenuTrigger);
  private readonly menu = viewChild(CdkMenu);

  protected readonly positions = STANDARD_DROPDOWN_BELOW_POSITIONS;
  protected readonly message = signal<MessageComponent | null>(null);

  toggle(message: MessageComponent, button: HTMLElement): void {
    if (this.message() === message) {
      return;
    }

    this.message.set(message);
    this.trigger().open(button.getBoundingClientRect());
    this.menu()?.focusFirstItem('mouse');
  }

  /** The tap that closes the menu may be on its button. Remembering the message until that tap is over keeps it from opening again. */
  protected onClosed(): void {
    const closed = this.message();
    setTimeout(() => this.message.update((current) => (current === closed ? null : current)));
  }
}
