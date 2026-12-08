import { InjectionToken } from '@angular/core';

/** API base URLs, read at startup from public/config.json so one build runs locally and in Docker (ADR-0005). */
export interface AppConfig {
  usersApiUrl: string;
  tasksApiUrl: string;
}

export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG');

export async function loadAppConfig(fetchConfig: typeof fetch = fetch): Promise<AppConfig> {
  const response = await fetchConfig('config.json');
  if (!response.ok) {
    throw new Error(`config.json could not be loaded (${response.status})`);
  }
  const config = (await response.json()) as Partial<AppConfig>;
  if (!config.usersApiUrl || !config.tasksApiUrl) {
    throw new Error('config.json must set usersApiUrl and tasksApiUrl');
  }
  const trim = (url: string) => url.replace(/\/+$/, '');
  return { usersApiUrl: trim(config.usersApiUrl), tasksApiUrl: trim(config.tasksApiUrl) };
}
