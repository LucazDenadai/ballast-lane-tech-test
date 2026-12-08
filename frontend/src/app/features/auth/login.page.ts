import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { toApiError } from '../../core/api/api-error';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './login.page.html',
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  /** Set by the sign-up page when the account was created but the automatic login failed. */
  protected readonly notice = (history.state as { notice?: string } | null)?.notice ?? null;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      // Take keyboard and screen-reader users to the first message to fix.
      // The form model, not the DOM's ng-invalid classes, which lag until the next change detection.
      const firstInvalid = Object.entries(this.form.controls).find(
        ([, control]) => control.invalid,
      )?.[0];
      this.host.nativeElement
        .querySelector<HTMLInputElement>(`[formControlName="${firstInvalid}"]`)
        ?.focus();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    try {
      const { email, password } = this.form.getRawValue();
      await this.auth.login(email, password);
      await this.router.navigate(['/board']);
    } catch (error) {
      // The API answers a wrong email and a wrong password with the same generic message (ADR-0004).
      this.error.set(toApiError(error).message);
    } finally {
      this.submitting.set(false);
    }
  }
}
