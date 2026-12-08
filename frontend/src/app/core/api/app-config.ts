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
  return {
    usersApiUrl: trimEnd(config.usersApiUrl, '/'),
    tasksApiUrl: trimEnd(config.tasksApiUrl, '/'),
  };
}

/** Drops trailing copies of one character; a loop, so no regular expression can backtrack. */
export function trimEnd(value: string, char: string): string {
  let end = value.length;
  while (end > 0 && value[end - 1] === char) {
    end--;
  }
  return value.slice(0, end);
}
