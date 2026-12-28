import { Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-panel',
  host: { class: 'block' },
  template: `
    <details class="group border border-line bg-surface" [open]="isOpen()" (toggle)="remember(details.open)" #details>
      <summary class="flex items-baseline gap-2 bg-raised px-2 py-1 text-bright pointer-coarse:py-2 group-open:border-b group-open:border-line">
        <span class="text-dim group-open:rotate-90" aria-hidden="true">▸</span>
        <span>{{ heading() }}</span>
        <span class="ml-auto text-xs text-dim">{{ note() }}</span>
      </summary>
      <div class="p-3"><ng-content /></div>
    </details>
  `,
})
export class PanelComponent {
  readonly heading = input.required<string>();
  readonly note = input('');
  readonly open = input(true);
  /** The key in local storage that keeps whether the panel is open. */
  readonly rememberAs = input<string>();

  protected readonly isOpen = computed(() => {
    const key = this.rememberAs();
    const remembered = key ? localStorage.getItem(key) : null;
    return remembered === null ? this.open() : remembered === 'true';
  });

  protected remember(isOpen: boolean): void {
    const key = this.rememberAs();
    if (key)
      localStorage.setItem(key, String(isOpen));
  }
}
