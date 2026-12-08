import { DOCUMENT } from '@angular/common';
import { computed, effect, inject, Injectable, signal } from '@angular/core';

const THEME_KEY = 'taskboard.theme';
type Scheme = 'light' | 'dark';

/**
 * Light or dark (OPT-11): the user's remembered choice, else the system preference, followed live.
 * Material 3 system colours switch with the body's `color-scheme`, so nothing else needs to change.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly body = inject(DOCUMENT).body;
  private readonly choice = signal(readChoice());
  private readonly systemDark = signal(false);

  readonly dark = computed(
    () => (this.choice() ?? (this.systemDark() ? 'dark' : 'light')) === 'dark',
  );

  constructor() {
    const query = matchMedia('(prefers-color-scheme: dark)');
    this.systemDark.set(query.matches);
    query.addEventListener('change', (event) => this.systemDark.set(event.matches));
    effect(() => (this.body.style.colorScheme = this.dark() ? 'dark' : 'light'));
  }

  toggle(): void {
    const next: Scheme = this.dark() ? 'light' : 'dark';
    this.choice.set(next);
    try {
      localStorage.setItem(THEME_KEY, next);
    } catch {
      // Storage blocked or full: the choice still applies, it just is not remembered.
    }
  }
}

function readChoice(): Scheme | null {
  try {
    const stored = localStorage.getItem(THEME_KEY);
    return stored === 'light' || stored === 'dark' ? stored : null;
  } catch {
    // Storage blocked (a SecurityError): follow the system rather than fail to start the app.
    return null;
  }
}
