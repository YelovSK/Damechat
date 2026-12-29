import { afterNextRender, Component, type ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LoginApi } from '@app/api/login.api';
import { ChatList } from '@app/state/chat-list';

/** Asks for the password. Reloads the page afterwards, so that everything that was refused is loaded again. */
@Component({
  selector: 'app-login',
  imports: [FormsModule],
  host: { class: 'grid flex-1 place-items-center p-4' },
  template: `
    <form class="grid w-72 max-w-full gap-3 border border-line bg-surface p-4" (ngSubmit)="logIn()">
      <h1 class="text-lg">dame<span class="text-accent">chat</span></h1>
      <label class="field">
        Password
        <input #input class="input" type="password" name="password" autocomplete="current-password" [(ngModel)]="password" />
      </label>
      <button type="submit" class="button-primary" [disabled]="!password()">Log in</button>
    </form>
  `,
})
export class LoginComponent {
  private readonly api = inject(LoginApi);
  private readonly input = viewChild.required<ElementRef<HTMLInputElement>>('input');
  protected readonly password = signal('');

  constructor() {
    // The login can also end without logging out, such as when the password changes.
    inject(ChatList).forget();
    afterNextRender(() => this.input().nativeElement.focus());
  }

  protected async logIn(): Promise<void> {
    await this.api.logIn(this.password());
    location.reload();
  }
}
