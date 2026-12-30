import { DestroyRef, inject, signal } from '@angular/core';
import type { CanDeactivateFn } from '@angular/router';
import { Dialogs } from './dialogs';

/** Something saved that a page changes in place. Knows whether it differs from what is saved. */
export class Edited<T extends object> {
  private readonly current = signal<T | null>(null);
  private saved: T | null = null;

  readonly value = this.current.asReadonly();

  /** Has to be called while a component is being created. */
  constructor() {
    const onUnload = (event: Event) => {
      if (this.isChanged()) {
        event.preventDefault();
      }
    };
    addEventListener('beforeunload', onUnload);
    inject(DestroyRef).onDestroy(() => removeEventListener('beforeunload', onUnload));
  }

  /** Starts over from what is saved. Null once that is deleted. */
  reset(saved: T | null): void {
    this.saved = structuredClone(saved);
    this.current.set(saved);
  }

  /** Takes over a part that was saved separately, and keeps changes to the rest. */
  patch(part: Partial<T>): void {
    this.saved = { ...this.saved!, ...part };
    this.current.update((value) => ({ ...value!, ...part }));
  }

  isChanged(): boolean {
    return JSON.stringify(this.current()) !== JSON.stringify(this.saved);
  }
}

/** Asks before leaving a page with changes that would be lost. */
export const keepChanges: CanDeactivateFn<{ readonly edited: Edited<object> }> = ({ edited }) =>
  !edited.isChanged() || inject(Dialogs).confirm('Leave without saving your changes?', 'Leave');
