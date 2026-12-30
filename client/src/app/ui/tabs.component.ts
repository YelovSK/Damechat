import { NgTemplateOutlet } from '@angular/common';
import { Component, contentChildren, Directive, inject, input, signal, TemplateRef } from '@angular/core';

/** One tab. Its content only exists while the tab is selected. */
@Directive({ selector: 'ng-template[appTab]' })
export class TabDirective {
  readonly label = input.required<string>({ alias: 'appTab' });
  readonly template = inject(TemplateRef);
}

let nextId = 0;

@Component({
  selector: 'app-tabs',
  imports: [NgTemplateOutlet],
  host: { class: 'flex min-h-0 flex-col' },
  template: `
    <div
      class="flex shrink-0 border-b border-line"
      role="tablist"
      (keydown.arrowRight)="move($event, 1)"
      (keydown.arrowLeft)="move($event, -1)"
    >
      @for (tab of tabs(); track tab) {
        <button
          type="button"
          role="tab"
          class="-mb-px border-b-2 px-3 py-2 hover:text-bright pointer-coarse:py-3"
          [class]="$index === selected() ? 'border-accent text-bright' : 'border-transparent text-dim'"
          [id]="id + $index"
          [attr.aria-selected]="$index === selected()"
          [tabindex]="$index === selected() ? 0 : -1"
          (click)="selected.set($index)"
        >
          {{ tab.label() }}
        </button>
      }
    </div>
    <div class="min-h-0 flex-1 overflow-auto p-3" role="tabpanel" [attr.aria-labelledby]="id + selected()">
      @if (tabs()[selected()]; as tab) {
        <ng-container [ngTemplateOutlet]="tab.template" />
      }
    </div>
  `,
})
export class TabsComponent {
  protected readonly id = `tabs-${nextId++}-`;
  protected readonly tabs = contentChildren(TabDirective);
  protected readonly selected = signal(0);

  protected move(event: Event, step: number): void {
    const next = (this.selected() + step + this.tabs().length) % this.tabs().length;
    this.selected.set(next);
    (event.currentTarget as HTMLElement).querySelectorAll('button')[next].focus();
  }
}
