import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { Component, contentChildren, Directive, input, output } from '@angular/core';

/** Something to do with a row. The row decides whether it becomes a button or a menu item. */
@Directive({ selector: 'ng-template[appRowAction]' })
export class RowActionDirective {
  readonly label = input.required<string>({ alias: 'appRowAction' });
  readonly run = output<void>();
}

/** One entry of a list in the settings, with room for its editor underneath. */
@Component({
  selector: 'app-settings-row',
  imports: [CdkMenu, CdkMenuItem, CdkMenuTrigger],
  host: { class: '@container block border-b border-line py-1' },
  template: `
    <div class="flex items-center gap-3">
      <ng-content select="app-avatar" />
      <div class="min-w-0 flex-1 @xl:flex @xl:items-baseline @xl:gap-3">
        <div class="flex min-w-0 flex-wrap items-baseline gap-x-3 @xl:max-w-1/2 @xl:shrink-0 @xl:flex-nowrap">
          <span class="min-w-0 wrap-anywhere text-bright @xl:truncate" [title]="name()">{{ name() }}</span>
          @if (defaultHint(); as hint) {
            <span class="tag" [title]="hint">default</span>
          }
        </div>
        @if (details(); as details) {
          <p class="min-w-0 truncate text-xs text-dim">{{ details }}</p>
        }
      </div>

      <div class="shrink-0 gap-3" [class]="actions().length > 1 ? 'hidden @xl:flex' : 'flex'">
        @for (action of actions(); track action) {
          <button type="button" class="action" (click)="action.run.emit()">{{ action.label() }}</button>
        }
      </div>
      @if (actions().length > 1) {
        <button
          type="button"
          class="-mr-3 shrink-0 px-3 py-2 text-dim hover:text-bright @xl:hidden pointer-coarse:py-3 pointer-coarse:pl-5"
          [attr.aria-label]="'Options for ' + name()"
          [cdkMenuTriggerFor]="menu"
        >⋯</button>
      }
      <ng-template #menu>
        <div class="menu" cdkMenu>
          @for (action of actions(); track action) {
            <button type="button" class="menu-item first-letter:uppercase" cdkMenuItem (cdkMenuItemTriggered)="action.run.emit()">{{ action.label() }}</button>
          }
        </div>
      </ng-template>
    </div>
    <ng-content />
  `,
})
export class SettingsRowComponent {
  readonly name = input.required<string>();
  readonly details = input('');
  /** What being the default means. Null for the others. */
  readonly defaultHint = input<string | null>(null);

  protected readonly actions = contentChildren(RowActionDirective);
}
