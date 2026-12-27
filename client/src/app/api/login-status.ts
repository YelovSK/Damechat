import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class LoginStatus {
  /** Whether the server has turned a request away for not being logged in. */
  readonly isMissing = signal(false);
}
