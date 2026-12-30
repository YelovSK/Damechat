import { Injectable } from '@angular/core';

/** A scroll position that still fits when the messages before it change their height. */
export interface Place {
  /** The first message in view. */
  messageId: number;
  /** How far below the top of the view it starts. Negative if it starts above. */
  offset: number;
}

/** Remembers where each branch was scrolled to, unless that was its end. */
@Injectable({ providedIn: 'root' })
export class ChatScroll {
  private readonly places = new Map<number, Place | null>();

  get(branchId: number): Place | null {
    return this.places.get(branchId) ?? null;
  }

  set(branchId: number, place: Place | null): void {
    this.places.set(branchId, place);
  }
}
