import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-file-button',
  template: `
    <button type="button" [class]="look()" (click)="files.click()">{{ label() }}</button>
    <input #files class="hidden" type="file" [accept]="accept()" [multiple]="multiple()" [attr.webkitdirectory]="folder() ? '' : null" (change)="pick(files)" />
  `,
})
export class FileButtonComponent {
  readonly label = input.required<string>();
  readonly accept = input('');
  readonly multiple = input(false);
  /** Picks a folder and gives all files in it, at any depth. */
  readonly folder = input(false);
  readonly look = input<'action' | 'button' | 'button-primary'>('action');

  readonly picked = output<File[]>();

  protected pick(input: HTMLInputElement): void {
    const files = [...(input.files ?? [])];

    // Otherwise picking the same file again wouldn't count as a change.
    input.value = '';
    if (files.length > 0) {
      this.picked.emit(files);
    }
  }
}
