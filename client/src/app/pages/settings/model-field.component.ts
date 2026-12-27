import { Component, computed, type ElementRef, input, model, signal, viewChild } from '@angular/core';
import type { ModelInfo } from '@app/api/models';
import { CompactNumberPipe } from '@app/ui/compact-number.pipe';
import { matches } from '@app/ui/matches';

/** A text box that suggests models. Takes any other id too, since not every server lists all it has. */
@Component({
  selector: 'app-model-field',
  imports: [CompactNumberPipe],
  host: { class: 'field' },
  template: `
    <label for="model">Model</label>
    <div class="relative">
      <input
        #box
        id="model"
        class="input"
        required
        autocomplete="off"
        spellcheck="false"
        role="combobox"
        aria-autocomplete="list"
        aria-controls="model-options"
        [attr.aria-expanded]="isOpen()"
        [attr.aria-activedescendant]="isOpen() && active() >= 0 ? 'model-option-' + active() : null"
        [value]="value()"
        (click)="open()"
        (input)="type(box.value)"
        (blur)="isOpen.set(false)"
        (keydown)="onKey($event)"
      />
      @if (isOpen() && found().length > 0) {
        <ul #list id="model-options" role="listbox" aria-label="Models" class="absolute inset-x-0 top-full z-10 max-h-72 overflow-auto border border-t-0 border-line-strong bg-raised py-1">
          @for (model of found(); track model.id; let index = $index) {
            <!-- Holding the mouse down would take the focus from the text box, which closes the list before the click. -->
            <li
              role="option"
              class="flex cursor-pointer items-baseline gap-3 px-2 py-1 hover:bg-accent-muted aria-selected:bg-accent-muted"
              [id]="'model-option-' + index"
              [attr.aria-selected]="index === active()"
              (mousedown)="$event.preventDefault()"
              (click)="pick(model)"
            >
              <span class="min-w-0 flex-1 truncate text-bright">{{ model.name ?? model.id }}</span>
              @if (model.name) {
                <span class="max-w-1/2 truncate text-xs text-dim max-sm:hidden">{{ model.id }}</span>
              }
              <span class="w-12 shrink-0 text-right text-xs text-dim" title="Context size in tokens">
                @if (model.contextLength; as size) {
                  {{ size | compactNumber }}
                }
              </span>
            </li>
          }
        </ul>
      }
    </div>
  `,
})
export class ModelFieldComponent {
  readonly models = input.required<ModelInfo[]>();
  /** The model's id. */
  readonly value = model.required<string>();

  private readonly list = viewChild<ElementRef<HTMLElement>>('list');
  protected readonly isOpen = signal(false);
  /** The index of the highlighted suggestion, or -1. */
  protected readonly active = signal(-1);
  /** Empty until something is typed, so that opening the list shows all models and not just the current one. */
  private readonly query = signal('');
  protected readonly found = computed(() => this.models().filter((model) => matches(this.query(), [model.name, model.id])));

  protected open(): void {
    if (!this.isOpen()) {
      this.query.set('');
      this.isOpen.set(true);
      this.highlight(this.found().findIndex((model) => model.id === this.value()));
    }
  }

  protected type(text: string): void {
    this.value.set(text);
    this.query.set(text);
    this.active.set(-1);
    this.isOpen.set(true);
  }

  protected pick(model: ModelInfo): void {
    this.value.set(model.id);
    this.isOpen.set(false);
  }

  protected onKey(event: KeyboardEvent): void {
    const isOpen = this.isOpen();
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      if (isOpen) {
        const step = event.key === 'ArrowDown' ? 1 : -1;
        this.highlight(Math.max(0, Math.min(this.found().length - 1, this.active() + step)));
      } else {
        this.open();
      }
    } else if (event.key === 'Enter' && isOpen) {
      const model = this.found()[this.active()];
      if (model) {
        this.pick(model);
      }
      this.isOpen.set(false);
    } else if (event.key === 'Escape' && isOpen) {
      this.isOpen.set(false);
    } else {
      return;
    }

    event.preventDefault();
  }

  private highlight(index: number): void {
    this.active.set(index);
    // Once the list has been rendered.
    setTimeout(() => this.list()?.nativeElement.children[index]?.scrollIntoView({ block: 'nearest' }));
  }
}
