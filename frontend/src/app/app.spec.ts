import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { AuthService, CurrentUser } from './core/auth/auth.service';

describe('App', () => {
  const user = signal<CurrentUser | null>(null);
  const auth = { user, logout: vi.fn() };

  async function render() {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    }).compileComponents();
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    user.set(null);
    vi.clearAllMocks();
  });

  it('renders the shell: a toolbar with the app name and a router outlet', async () => {
    const element = await render();

    expect(element.querySelector('mat-toolbar')?.textContent).toContain('Task Board');
    expect(element.querySelector('router-outlet')).not.toBeNull();
    expect(element.querySelector('button')).toBeNull();
  });

  it('shows the user name and a logout button when logged in', async () => {
    user.set({ name: 'Demo User', email: 'demo@taskboard.dev' });
    const element = await render();

    expect(element.querySelector('mat-toolbar')?.textContent).toContain('Demo User');
    element.querySelector<HTMLButtonElement>('button')!.click();
    expect(auth.logout).toHaveBeenCalled();
  });

  it('brands the toolbar with a decorative app icon (OPT-10)', async () => {
    const element = await render();

    const icon = element.querySelector('mat-toolbar mat-icon');
    expect(icon).not.toBeNull();
    expect(icon?.getAttribute('aria-hidden')).toBe('true');
    expect(element.querySelector('mat-toolbar.brand')).not.toBeNull();
  });
});
