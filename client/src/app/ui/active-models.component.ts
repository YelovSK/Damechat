import { Component, inject } from '@angular/core';
import { ModelSelection } from '@app/state/model-selection';

/** The models that write the next replies. */
@Component({
  selector: 'app-active-models',
  host: { class: 'flex min-w-0 gap-x-3' },
  template: `
    @for (profile of models.active(); track profile.id) {
      <span class="max-w-full min-w-0 truncate">
        <span class="mr-1.5 inline-block size-2" [style.background]="models.colorOf(profile.model)"></span>{{ profile.name }}
      </span>
    } @empty {
      <span class="text-error">no model</span>
    }
  `,
})
export class ActiveModelsComponent {
  protected readonly models = inject(ModelSelection);
}
