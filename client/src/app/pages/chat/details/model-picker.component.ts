import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ModelSelection } from '@app/state/model-selection';

@Component({
  selector: 'app-model-picker',
  imports: [RouterLink],
  template: `
    @for (profile of models.profiles(); track profile.id) {
      <label class="check">
        <input type="checkbox" [checked]="models.pickedIds().includes(profile.id)" (change)="models.toggle(profile.id)" />
        <span class="size-2 shrink-0" [style.background]="models.colorOf(profile.model)"></span>
        {{ profile.name }}
      </label>
    } @empty {
      <p class="text-dim">Add a model in the <a class="link" routerLink="/settings">settings</a> first.</p>
    }
    @if (models.profiles().length > 0 && models.pickedIds().length === 0) {
      <p class="mt-2 text-xs text-dim">
        @if (models.active()[0]; as byDefault) {
          None picked, so {{ byDefault.name }} replies.
        } @else {
          Pick one, or set a default model in the <a class="link" routerLink="/settings">settings</a>.
        }
      </p>
    }
  `,
})
export class ModelPickerComponent {
  protected readonly models = inject(ModelSelection);
}
