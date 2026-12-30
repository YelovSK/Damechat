import { ViewportScroller } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { type ApplicationConfig, provideZonelessChangeDetection } from '@angular/core';
import { PreloadAllModules, provideRouter, withComponentInputBinding, withInMemoryScrolling, withPreloading, withRouterConfig } from '@angular/router';
import { errorInterceptor } from './api/error.interceptor';
import { routes } from './app.routes';
import { MainScroller } from './frame/main-scroller';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZonelessChangeDetection(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'enabled' }),
      withPreloading(PreloadAllModules),
      // Staying on a page after pressing back would otherwise drop it from the browser's history.
      withRouterConfig({ canceledNavigationResolution: 'computed' }),
    ),
    { provide: ViewportScroller, useClass: MainScroller },
    provideHttpClient(withInterceptors([errorInterceptor])),
  ],
};
