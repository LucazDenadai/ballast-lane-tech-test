import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { SignUpPage } from './sign-up.page';

describe('SignUpPage', () => {
  const auth = { signUp: vi.fn(), login: vi.fn() };
  let navigate: ReturnType<typeof vi.fn>;

  async function render() {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [SignUpPage],
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    }).compileComponents();
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true) as never;
    const fixture = TestBed.createComponent(SignUpPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const type = (name: string, value: string) => {
      const input = element.querySelector<HTMLInputElement>(`input[formControlName="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    const fillValid = () => {
      type('name', 'Ana');
      type('email', 'ana@x.dev');
      type('password', 'Correct#Horse9');
    };
    const submit = async () => {
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      await fixture.whenStable();
    };
    const errorFor = (name: string) =>
      element
        .querySelector(`input[formControlName="${name}"]`)
        ?.closest('mat-form-field')
        ?.querySelector('mat-error')?.textContent;
    return { element, type, fillValid, submit, errorFor };
  }

  it('shows field messages for invalid data without calling the API', async () => {
    const { type, submit, errorFor } = await render();
    type('email', 'nope');
    type('password', 'short');

    await submit();

    expect(errorFor('name')).toContain('Enter your name.');
    expect(errorFor('email')).toContain('Enter a valid email address.');
    expect(errorFor('password')).toContain('Meet every rule below.');
    expect(auth.signUp).not.toHaveBeenCalled();
  });

  it('shows the password checklist and a link back to login', async () => {
    const { element } = await render();

    expect(element.querySelector('app-password-checklist')).not.toBeNull();
    expect(element.querySelector('a[href="/login"]')).not.toBeNull();
    const checklistId = element.querySelector('app-password-checklist ul')?.id;
    expect(checklistId).toBeTruthy();
    expect(
      element.querySelector('input[formControlName="password"]')?.getAttribute('aria-describedby'),
    ).toContain(checklistId);
  });

  it('creates the account, logs in and goes to the board', async () => {
    const { fillValid, submit } = await render();
    auth.signUp.mockResolvedValue(undefined);
    auth.login.mockResolvedValue(undefined);
    fillValid();

    await submit();

    expect(auth.signUp).toHaveBeenCalledWith('Ana', 'ana@x.dev', 'Correct#Horse9');
    expect(auth.login).toHaveBeenCalledWith('ana@x.dev', 'Correct#Horse9');
    expect(navigate).toHaveBeenCalledWith(['/board']);
  });

  it('shows API validation errors on their fields', async () => {
    const { fillValid, submit, errorFor } = await render();
    auth.signUp.mockRejectedValue(
      new HttpErrorResponse({
        status: 400,
        error: { errors: { password: ['This password is too common.'] } },
      }),
    );
    fillValid();

    await submit();

    expect(errorFor('password')).toContain('This password is too common.');
  });

  it('shows an already registered email on the email field and focuses it', async () => {
    const { element, fillValid, submit, errorFor } = await render();
    auth.signUp.mockRejectedValue(
      new HttpErrorResponse({
        status: 409,
        error: { detail: 'This email is already registered.' },
      }),
    );
    fillValid();

    await submit();

    expect(errorFor('email')).toContain('This email is already registered.');
    expect(document.activeElement).toBe(element.querySelector('input[formControlName="email"]'));
  });

  it('sends the user to login when the account was created but the login failed', async () => {
    const { fillValid, submit } = await render();
    auth.signUp.mockResolvedValue(undefined);
    auth.login.mockRejectedValue(new HttpErrorResponse({ status: 0 }));
    fillValid();

    await submit();

    expect(navigate).toHaveBeenCalledWith(['/login'], {
      state: { notice: 'Account created. Please log in.' },
    });
  });

  it('welcomes the user with what the app is for (OPT-10)', async () => {
    const { element } = await render();

    expect(element.querySelector('.welcome')?.textContent).toContain('Task Board');
  });
});
