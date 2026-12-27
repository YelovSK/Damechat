import { DestroyRef, Directive, inject, TemplateRef } from '@angular/core';
import { Layout } from './layout';

/** Shows a page's template in the details panel for as long as the page is open. */
@Directive({ selector: 'ng-template[appDetails]' })
export class DetailsDirective {
  constructor() {
    const layout = inject(Layout);
    const template = inject(TemplateRef);
    layout.details.set(template);

    // The next page may already have put its own there.
    inject(DestroyRef).onDestroy(() => layout.details.update((current) => (current === template ? null : current)));
  }
}
