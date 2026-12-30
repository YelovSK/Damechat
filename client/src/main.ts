import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app/app.component';
import { appConfig } from './app/app.config';

const fonts = ['1em "JetBrains Mono Variable"', '1em "Noto Sans Variable"', 'italic 1em "Noto Sans Variable"'];

// Text shown before its font arrives jumps when it does. Letters and symbols are in separate files, so this asks for one of each.
await Promise.allSettled(fonts.map((font) => document.fonts.load(font, 'a▸')));

bootstrapApplication(AppComponent, appConfig).catch((error) => console.error(error));
