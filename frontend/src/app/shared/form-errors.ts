import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormGroup } from '@angular/forms';
import { toApiError } from '../core/api/api-error';

/**
 * Shows an API error on a form: ValidationProblemDetails messages go on their controls as a `server` error
 * (cleared by the next edit), a 409 goes on `conflictField` if given. Returns the message for a banner,
 * or null when everything is shown on the fields.
 */
export function showApiErrors(
  form: FormGroup,
  error: unknown,
  conflictField?: string,
): string | null {
  const { message, fields } = toApiError(error);
  if (conflictField && error instanceof HttpErrorResponse && error.status === 409) {
    fields[conflictField] = [message];
  }

  const controls = form.controls as Record<string, AbstractControl>;
  const entries = Object.entries(fields);
  const shown = entries.filter(([field]) => field in controls);
  for (const [field, messages] of shown) {
    controls[field].setErrors({ server: messages.join(' ') });
    controls[field].markAsTouched();
  }

  if (shown.length > 0) {
    return null;
  }
  // Field errors no control matches (e.g. a JSON binding error): show their text, not "fix the highlighted fields".
  return entries.length > 0 ? entries.flatMap(([, messages]) => messages).join(' ') : message;
}

/** Focuses the first invalid control in form order. Uses the form model: the DOM's ng-invalid classes lag. */
export function focusFirstInvalid(form: FormGroup, host: HTMLElement): void {
  const firstInvalid = Object.entries(form.controls).find(([, control]) => control.invalid)?.[0];
  if (firstInvalid) {
    host.querySelector<HTMLElement>(`[formControlName="${firstInvalid}"]`)?.focus();
  }
}
