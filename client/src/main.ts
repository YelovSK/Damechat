import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app/app.component';
import { appConfig } from './app/app.config';

// Otherwise the browser waits until there is text to show, which then jumps when its font arrives.
// The letter picks the file with the Latin alphabet.
for (const style of ['normal', 'italic']) {
  void document.fonts.load(`${style} 1em "Noto Sans Variable"`, 'a');
}

// The symbols are in a file of their own. Even if only one of them is used, a late font makes the browser lay out everything again.
void document.fonts.load('1em "JetBrains Mono Variable"', '▸');

bootstrapApplication(AppComponent, appConfig).catch((error) => console.error(error));
