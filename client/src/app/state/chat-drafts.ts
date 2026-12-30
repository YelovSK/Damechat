import { Injectable, signal } from '@angular/core';

/** What was typed into each branch but not sent yet. */
@Injectable({ providedIn: 'root' })
export class ChatDrafts {
  private readonly texts = signal<ReadonlyMap<number, string>>(new Map());

  get(branchId: number): string {
    return this.texts().get(branchId) ?? '';
  }

  set(branchId: number, text: string): void {
    this.texts.update((texts) => new Map(texts).set(branchId, text));
  }
}
