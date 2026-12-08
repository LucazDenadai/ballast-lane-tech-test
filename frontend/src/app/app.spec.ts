import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { AuthService, CurrentUser } from './core/auth/auth.service';
import { ThemeService } from './core/theme/theme.service';

describe('App', () => {
  const user = signal<CurrentUser | null>(null);
  const auth = { user, logout: vi.fn() };
  const dark = signal(false);
  const theme = { dark, toggle: vi.fn() };

  async function render() {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
        { provide: ThemeService, useValue: theme },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    user.set(null);
    dark.set(false);
    vi.clearAllMocks();
  });

  it('renders the shell: a toolbar with the app name and a router outlet', async () => {
    const element = await render();

    expect(element.querySelector('mat-toolbar')?.textContent).toContain('Task Board');
    expect(element.querySelector('router-outlet')).not.toBeNull();
    expect(element.textContent).not.toContain('Log out');
  });

  it('shows the user name and a logout button when logged in', async () => {
    user.set({ name: 'Demo User', email: 'demo@taskboard.dev' });
    const element = await render();

    expect(element.querySelector('mat-toolbar')?.textContent).toContain('Demo User');
    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Log out'))!
      .click();
    expect(auth.logout).toHaveBeenCalled();
  });

  it('brands the toolbar with a decorative app icon (OPT-10)', async () => {
    const element = await render();

    const icon = element.querySelector('mat-toolbar mat-icon');
    expect(icon).not.toBeNull();
    expect(icon?.getAttribute('aria-hidden')).toBe('true');
    expect(element.querySelector('mat-toolbar.brand')).not.toBeNull();
  });

  it('offers a labelled theme toggle, also before logging in (OPT-11)', async () => {
    const element = await render();

    const toggle = element.querySelector<HTMLButtonElement>(
      'button[aria-label="Switch to dark mode"]',
    );
    expect(toggle).not.toBeNull();
    toggle!.click();
    expect(theme.toggle).toHaveBeenCalled();
  });

  it('names the light mode switch when dark (OPT-11)', async () => {
    dark.set(true);
    const element = await render();

    expect(element.querySelector('button[aria-label="Switch to light mode"]')).not.toBeNull();
  });
});
