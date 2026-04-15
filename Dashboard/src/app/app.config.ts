import { APP_INITIALIZER, ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';

import { routes } from './app.routes';
import { provideClientHydration } from '@angular/platform-browser';
import { APP_SETTINGS } from './core/app-settings';
import { AppSettingsService } from './core/app-settings.service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes),
    provideClientHydration(),
    provideHttpClient(),
    {
      provide: APP_INITIALIZER,
      multi: true,
      deps: [AppSettingsService],
      useFactory: (settings: AppSettingsService) => () => settings.load()
    },
    {
      provide: APP_SETTINGS,
      deps: [AppSettingsService],
      useFactory: (settings: AppSettingsService) => settings.get()
    }
  ]
};
