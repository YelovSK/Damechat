import { Component, inject, Injectable, signal } from '@angular/core';

interface Toast {
  id: number;
  message: string;
  isError: boolean;
}

const INFO_DURATION_MS = 2500;

@Injectable({ providedIn: 'root' })
export class Toasts {
  private readonly items = signal<Toast[]>([]);
  private nextId = 0;

  readonly all = this.items.asReadonly();

  info(message: string): void {
    const id = this.add(message, false);
    setTimeout(() => this.dismiss(id), INFO_DURATION_MS);
  }

  /** Stays until dismissed. */
  error(message: string): void {
    if (!this.items().some((toast) => toast.message === message)) {
      this.add(message, true);
    }
  }

  dismiss(id: number): void {
    this.items.update((toasts) => toasts.filter((toast) => toast.id !== id));
  }

  private add(message: string, isError: boolean): number {
    const id = this.nextId++;
    this.items.update((toasts) => [...toasts, { id, message, isError }]);
    return id;
  }
}

@Component({
  selector: 'app-toasts',
  host: { class: 'fixed right-4 bottom-10 z-30 grid w-96 max-w-[calc(100vw-2rem)] gap-2', 'aria-live': 'polite' },
  template: `
    @for (toast of toasts.all(); track toast.id) {
      <div
        class="flex items-start gap-3 border bg-raised px-3 py-2"
        [class]="toast.isError ? 'border-error text-error' : 'border-line-strong text-text'"
        [attr.role]="toast.isError ? 'alert' : null"
      >
        <span class="min-w-0 flex-1 wrap-anywhere whitespace-pre-line">{{ toast.message }}</span>
        <button type="button" class="action" (click)="toasts.dismiss(toast.id)">dismiss</button>
      </div>
    }
  `,
})
export class ToastsComponent {
  protected readonly toasts = inject(Toasts);
}
