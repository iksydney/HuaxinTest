import { InjectionToken } from '@angular/core';

export type AppSettings = {
  apiBaseUrl: string;
};

export const APP_SETTINGS = new InjectionToken<AppSettings>('APP_SETTINGS');

