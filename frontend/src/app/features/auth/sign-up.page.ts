import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { toApiError } from '../../core/api/api-error';
import { AuthService } from '../../core/auth/auth.service';
import { PasswordChecklistComponent } from './password-checklist.component';
import { checkPassword } from './password-policy';

/** Same limits as the API's User entity. */
const NAME_MAX_LENGTH = 100;
const EMAIL_MAX_LENGTH = 254;

function passwordPolicy(control: AbstractControl<string>): ValidationErrors | null {
  const email = (control.parent?.get('email')?.value as string | undefined) ?? '';
  return checkPassword(control.value, email).every((rule) => rule.met) ? null : { policy: true };
}

@Component({
  selector: 'app-sign-up-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    PasswordChecklistComponent,
  ],
  templateUrl: './sign-up.page.html',
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignUpPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(EMAIL_MAX_LENGTH)]],
    password: ['', [Validators.required, passwordPolicy]],
  });
  protected readonly password = toSignal(this.form.controls.password.valueChanges, {
    initialValue: '',
  });
  protected readonly email = toSignal(this.form.controls.email.valueChanges, { initialValue: '' });
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    // The policy forbids the email name in the password, so a new email re-checks the password.
    this.form.controls.email.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.form.controls.password.updateValueAndValidity({ emitEvent: false }));
  }

  protected async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    const { name, email, password } = this.form.getRawValue();
    try {
      await this.auth.signUp(name, email, password);
    } catch (error) {
      this.showApiError(error);
      this.submitting.set(false);
      return;
    }
    try {
      await this.auth.login(email, password);
      await this.router.navigate(['/board']);
    } catch {
      // The account exists: retrying the sign-up would only answer 409, so send the user to log in.
      await this.router.navigate(['/login'], {
        state: { notice: 'Account created. Please log in.' },
      });
    } finally {
      this.submitting.set(false);
    }
  }

  private showApiError(error: unknown): void {
    const { message, fields } = toApiError(error);
    if (error instanceof HttpErrorResponse && error.status === 409) {
      fields['email'] = [message];
    }
    const controls = this.form.controls as Record<string, AbstractControl>;
    const shown = Object.entries(fields).filter(([field]) => field in controls);
    for (const [field, messages] of shown) {
      controls[field].setErrors({ server: messages.join(' ') });
      controls[field].markAsTouched();
    }
    if (shown.length === 0) {
      this.error.set(message);
    } else {
      this.focusFirstInvalid();
    }
  }

  // The form model, not the DOM's ng-invalid classes, which lag until the next change detection.
  private focusFirstInvalid(): void {
    const firstInvalid = Object.entries(this.form.controls).find(
      ([, control]) => control.invalid,
    )?.[0];
    this.host.nativeElement
      .querySelector<HTMLInputElement>(`[formControlName="${firstInvalid}"]`)
      ?.focus();
  }
}
