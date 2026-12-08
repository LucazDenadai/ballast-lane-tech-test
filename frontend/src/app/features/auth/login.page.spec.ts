import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { LoginPage } from './login.page';

describe('LoginPage', () => {
  const auth = { login: vi.fn() };

  async function render() {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    }).compileComponents();
    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const type = (label: string, value: string) => {
      const input = element.querySelector<HTMLInputElement>(`input[formControlName="${label}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    const submit = async () => {
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      await fixture.whenStable();
    };
    return { element, type, submit };
  }

  it('shows the notice passed by the sign-up page', async () => {
    history.replaceState({ notice: 'Account created. Please log in.' }, '');
    const { element } = await render();
    history.replaceState(null, '');

    expect(element.querySelector('[role="status"]')?.textContent).toContain(
      'Account created. Please log in.',
    );
  });

  it('offers a link to sign up', async () => {
    const { element } = await render();

    expect(element.querySelector('a[href="/sign-up"]')).not.toBeNull();
  });

  it('shows field messages for invalid data without calling the API', async () => {
    const { element, type, submit } = await render();
    type('email', 'not-an-email');

    await submit();

    expect(element.textContent).toContain('Enter a valid email address.');
    expect(element.textContent).toContain('Enter your password.');
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('moves focus to the first invalid field', async () => {
    const { element, type, submit } = await render();
    type('email', 'demo@taskboard.dev');

    await submit();

    expect(document.activeElement).toBe(element.querySelector('input[formControlName="password"]'));
  });

  it('logs in and goes to the board', async () => {
    const { type, submit } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    auth.login.mockResolvedValue(undefined);
    type('email', 'demo@taskboard.dev');
    type('password', 'Kanban#Board2026');

    await submit();

    expect(auth.login).toHaveBeenCalledWith('demo@taskboard.dev', 'Kanban#Board2026');
    expect(navigate).toHaveBeenCalledWith(['/board']);
  });

  it('shows the generic message from the API when the credentials are wrong', async () => {
    const { element, type, submit } = await render();
    auth.login.mockRejectedValue(
      new HttpErrorResponse({
        status: 401,
        error: { detail: 'The email or password is incorrect.' },
      }),
    );
    type('email', 'demo@taskboard.dev');
    type('password', 'wrong');

    await submit();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'The email or password is incorrect.',
    );
  });

  it('welcomes the user with what the app is for (OPT-10)', async () => {
    const { element } = await render();

    expect(element.querySelector('.welcome')?.textContent).toContain('Task Board');
  });
});
