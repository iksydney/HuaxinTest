import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { AppSettings } from './app-settings';

@Injectable({ providedIn: 'root' })
export class AppSettingsService {
  private settings: AppSettings | null = null;

  constructor(private readonly http: HttpClient) {}

  async load(): Promise<void> {
    this.settings = await firstValueFrom(this.http.get<AppSettings>('/appsettings.json'));
  }

  get(): AppSettings {
    if (!this.settings) {
      throw new Error('App settings not loaded.');
    }
    return this.settings;
  }
}

