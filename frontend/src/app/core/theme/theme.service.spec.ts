import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService (OPT-11)', () => {
  let systemDark: boolean;
  let systemListener: ((event: { matches: boolean }) => void) | undefined;

  function create() {
    TestBed.configureTestingModule({});
    const theme = TestBed.inject(ThemeService);
    TestBed.tick();
    return theme;
  }

  beforeEach(() => {
    localStorage.clear();
    document.body.style.colorScheme = '';
    systemDark = false;
    systemListener = undefined;
    window.matchMedia = vi.fn().mockImplementation(() => ({
      matches: systemDark,
      addEventListener: (_: string, listener: (event: { matches: boolean }) => void) =>
        (systemListener = listener),
      removeEventListener: vi.fn(),
    })) as unknown as typeof window.matchMedia;
  });

  it('follows the system preference when the user has not chosen', () => {
    systemDark = true;
    const theme = create();

    expect(theme.dark()).toBe(true);
    expect(document.body.style.colorScheme).toBe('dark');
  });

  it('follows a change of the system preference while open', () => {
    const theme = create();
    expect(theme.dark()).toBe(false);

    systemListener!({ matches: true });
    TestBed.tick();

    expect(theme.dark()).toBe(true);
    expect(document.body.style.colorScheme).toBe('dark');
  });

  it('switches scheme at once and remembers the choice', () => {
    const theme = create();

    theme.toggle();
    TestBed.tick();

    expect(theme.dark()).toBe(true);
    expect(document.body.style.colorScheme).toBe('dark');
    expect(localStorage.getItem('taskboard.theme')).toBe('dark');
  });

  it('prefers the remembered choice over the system preference', () => {
    systemDark = true;
    localStorage.setItem('taskboard.theme', 'light');

    const theme = create();

    expect(theme.dark()).toBe(false);
    expect(document.body.style.colorScheme).toBe('light');
  });
});
