import { ChangeDetectorRef, Component, computed, ElementRef, inject, input, model, output, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Participant } from '@app/api/models';
import { Impersonation } from '@app/state/impersonation';
import { ActiveModelsComponent } from '@app/ui/active-models.component';

/** Where the user writes the next message, or tells a model how to write it for them. */
@Component({
  selector: 'app-message-box',
  imports: [ActiveModelsComponent, FormsModule],
  host: { class: 'block shrink-0' },
  styles: `
    @reference '../../../styles.css';

    .text-box {
      @apply block field-sizing-content max-h-[40dvh] min-h-16 w-full resize-none px-3 py-2 font-prose text-prose outline-none placeholder:text-dim max-sm:min-h-11.5 max-sm:min-w-0 max-sm:flex-1 max-sm:py-2.5 max-sm:placeholder:truncate;
    }

    .icon-button {
      @apply grid h-11.5 w-10 shrink-0 place-items-center text-accent disabled:text-line-strong sm:hidden;
    }

    /* A tap meant for the button that was there before must not hit the one that took its place. */
    @media (width < 40rem) {
      .takes-turns {
        height: 3rem;
        width: 5rem;
        padding: 0;
        animation: ignore-taps 400ms;
      }
    }

    @keyframes ignore-taps {
      from,
      to {
        pointer-events: none;
      }
    }
  `,
  templateUrl: './message-box.component.html',
})
export class MessageBoxComponent {
  private readonly box = viewChild.required<ElementRef<HTMLTextAreaElement>>('box');
  private readonly changes = inject(ChangeDetectorRef);
  protected readonly impersonation = inject(Impersonation);

  readonly isSaved = input.required<boolean>();
  readonly isGenerating = input.required<boolean>();
  readonly persona = input.required<Participant | null>();
  readonly draft = model.required<string>();

  /** Emits the message. The draft is left for the parent to clear, once the message has arrived. */
  readonly send = output<string>();
  /** Stops the replies being written. */
  readonly stop = output<void>();
  readonly reroll = output<void>();

  /** While a model writes, be it a reply or the user's message. */
  readonly isBusy = computed(() => this.isGenerating() || this.impersonation.isWriting());
  protected readonly hasText = computed(() => this.draft().trim() !== '');

  /** On-screen keyboards have no Shift+Enter, so there Enter makes the new line. */
  private readonly entersNewLines = matchMedia('(pointer: coarse)').matches;

  protected readonly placeholder = computed(() => {
    if (this.impersonation.isWriting()) {
      return 'Writing…';
    }
    return this.entersNewLines ? 'Write a message' : 'Enter to send, Shift+Enter for a new line';
  });

  isDraft(element: HTMLElement): boolean {
    return element === this.box().nativeElement && !this.impersonation.isDirecting();
  }

  focus(): void {
    this.box().nativeElement.focus();
  }

  onStop(): void {
    if (this.impersonation.isWriting()) {
      this.impersonation.stop();
    } else {
      this.stop.emit();
    }
  }

  protected submit(): void {
    if (this.isBusy()) {
      return;
    }

    const content = this.draft().trim();
    if (this.impersonation.isDirecting()) {
      this.impersonation.write();
      // On phones the keyboard would cover what is being written.
      if (!this.entersNewLines) {
        this.focusNewBox();
      }
    } else if (content) {
      this.send.emit(content);
    }
  }

  protected setDirecting(isDirecting: boolean): void {
    this.impersonation.isDirecting.set(isDirecting);
    this.focusNewBox();
  }

  protected undo(): void {
    this.impersonation.undo();
    this.focus();
  }

  protected onEnter(event: Event): void {
    if (!this.entersNewLines && !(event as KeyboardEvent).shiftKey) {
      event.preventDefault();
      this.submit();
    }
  }

  /** Phones only open the keyboard for a focus during the tap itself, so this can't wait for the next render. */
  private focusNewBox(): void {
    this.changes.detectChanges();
    this.focus();
  }
}
