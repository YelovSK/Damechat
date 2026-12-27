import { Dialog, DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Component, inject, Injectable, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';

interface DialogData {
  message: string;
  action: string;
  /** Shows a text field when set. */
  text: string | null;
}

@Component({
  selector: 'app-dialog',
  imports: [FormsModule],
  template: `
    <form class="grid w-96 max-w-[90vw] gap-4 border border-line-strong bg-surface p-4" (ngSubmit)="ref.close(text())">
      <p class="text-bright">{{ data.message }}</p>
      @if (data.text !== null) {
        <input class="input" name="text" required autocomplete="off" [attr.aria-label]="data.message" [(ngModel)]="text" />
      }
      <div class="flex justify-end gap-2">
        <button type="button" class="button" (click)="ref.close()">Cancel</button>
        <button type="submit" class="button-primary" [disabled]="data.text !== null && !text().trim()">{{ data.action }}</button>
      </div>
    </form>
  `,
})
class DialogComponent {
  protected readonly data = inject<DialogData>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly text = signal(this.data.text ?? '');
}

@Injectable({ providedIn: 'root' })
export class Dialogs {
  private readonly dialog = inject(Dialog);

  async confirm(message: string, action: string): Promise<boolean> {
    return (await this.open({ message, action, text: null })) !== undefined;
  }

  /** The entered text, or null if the user cancelled. */
  async prompt(message: string, action: string, text = ''): Promise<string | null> {
    return (await this.open({ message, action, text }))?.trim() ?? null;
  }

  private open(data: DialogData): Promise<string | undefined> {
    const ref = this.dialog.open<string>(DialogComponent, {
      data,
      ariaLabel: data.message,
      backdropClass: 'bg-background/70',
    });
    return firstValueFrom(ref.closed);
  }
}
