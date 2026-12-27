import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ErrorService {
  private readonly current = signal<string | null>(null);
  readonly message = this.current.asReadonly();

  show(message: string): void {
    this.current.set(message);
  }

  clear(): void {
    this.current.set(null);
  }
}
