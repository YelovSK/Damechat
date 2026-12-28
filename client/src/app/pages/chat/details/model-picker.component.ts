import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ModelSelection } from '@app/state/model-selection';

@Component({
  selector: 'app-model-picker',
  imports: [RouterLink],
  template: `
    @for (profile of models.profiles(); track profile.id) {
      @let isActive = models.active().includes(profile);
      <!-- A native checkbox would uncheck itself even when the default has to stay on. -->
      <button type="button" role="checkbox" class="group/model check w-full text-left" [attr.aria-checked]="isActive" [title]="profile.name" (click)="models.toggle(profile.id)">
        <span class="size-3 shrink-0 border border-current" [class.bg-current]="isActive" [style.color]="models.colorOf(profile.model)"></span>
        <span class="min-w-0 truncate group-hover/model:text-bright" [class]="isActive ? 'text-text' : 'text-dim'">{{ profile.name }}</span>
      </button>
    } @empty {
      <p class="text-dim">Add a model in the <a class="link" routerLink="/settings">settings</a> first.</p>
    }
    @if (models.profiles().length > 0 && models.active().length === 0) {
      <p class="mt-2 text-xs text-dim">Pick one, or set a default model in the <a class="link" routerLink="/settings">settings</a>.</p>
    }
  `,
})
export class ModelPickerComponent {
  protected readonly models = inject(ModelSelection);
}
