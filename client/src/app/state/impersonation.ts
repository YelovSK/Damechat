import { computed, effect, inject, Injectable, linkedSignal, signal, untracked } from '@angular/core';
import { Toasts } from '@app/ui/toasts';
import { finalize, type Subscription } from 'rxjs';
import { ChatDrafts } from './chat-drafts';
import { ChatSession } from './chat-session';
import { ModelSelection } from './model-selection';

/** Lets a model write the user's next message into the draft of the open branch. */
@Injectable({ providedIn: 'root' })
export class Impersonation {
  private readonly drafts = inject(ChatDrafts);
  private readonly models = inject(ModelSelection);
  private readonly session = inject(ChatSession);
  private readonly toasts = inject(Toasts);

  /** Whether the user is saying what they want, instead of writing the message themselves. */
  readonly isDirecting = linkedSignal({ source: this.session.branchId, computation: () => false });
  /** What the user wants from the message. */
  readonly directions = linkedSignal({ source: this.session.branchId, computation: () => '' });

  private readonly writing = signal<Subscription | null>(null);
  readonly isWriting = computed(() => this.writing() !== null);

  private readonly written = signal<{ text: string; replaced: string } | null>(null);

  /** What the user had written themselves, until they change or send what replaced it. */
  private readonly replaced = computed(() => {
    const branchId = this.session.branchId();
    const written = this.written();
    return branchId !== null && written?.text === this.drafts.get(branchId) ? written.replaced : null;
  });
  readonly canUndo = computed(() => !this.isWriting() && !!this.replaced());

  constructor() {
    effect(() => {
      this.session.branchId();
      untracked(() => this.stop());
    });
  }

  write(): void {
    const branchId = this.session.branchId()!;
    const replaced = this.replaced() ?? this.drafts.get(branchId);
    let text = '';
    const show = () => {
      this.written.set({ text, replaced });
      this.drafts.set(branchId, text);
    };

    show();
    this.isDirecting.set(false);
    this.writing.set(
      this.session
        .impersonate(this.directions().trim(), this.models.pickedIds()[0] ?? null)
        .pipe(
          finalize(() => {
            this.writing.set(null);
            if (text === '') {
              this.written.set(null);
              this.drafts.set(branchId, replaced);
            }
          }),
        )
        .subscribe({
          next: (event) => {
            if (event.error !== null) {
              this.toasts.error(event.error);
            } else {
              text = (text + event.text).trimStart();
              show();
            }
          },
          // The interceptor has already told the user.
          error: () => {},
        }),
    );
  }

  /** Keeps what is there so far. */
  stop(): void {
    this.writing()?.unsubscribe();
  }

  undo(): void {
    this.drafts.set(this.session.branchId()!, this.replaced()!);
    this.written.set(null);
  }
}
