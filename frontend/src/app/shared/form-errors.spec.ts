import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { focusFirstInvalid, showApiErrors } from './form-errors';

describe('form errors', () => {
  const form = () =>
    new FormGroup({
      email: new FormControl('a@b.c', { nonNullable: true }),
      password: new FormControl('x', { nonNullable: true }),
    });

  it('puts API field errors on the matching controls and returns no banner message', () => {
    const group = form();
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { password: ['Too common.', 'Add a digit.'] } },
    });

    expect(showApiErrors(group, error)).toBeNull();
    expect(group.controls.password.getError('server')).toBe('Too common. Add a digit.');
    expect(group.controls.password.touched).toBe(true);
  });

  it('returns the field messages as the banner when no field matches the form', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { '$.dueDate': ['The JSON value is invalid.'] } },
    });

    expect(showApiErrors(form(), error)).toBe('The JSON value is invalid.');
  });

  it('puts a 409 conflict on the given field', () => {
    const group = form();
    const error = new HttpErrorResponse({
      status: 409,
      error: { detail: 'This email is already registered.' },
    });

    expect(showApiErrors(group, error, 'email')).toBeNull();
    expect(group.controls.email.getError('server')).toBe('This email is already registered.');
  });

  it('returns the message for any other error', () => {
    expect(showApiErrors(form(), new HttpErrorResponse({ status: 0 }))).toBe(
      'The server cannot be reached. Please try again later.',
    );
  });

  it('focuses the first invalid control, in form order', () => {
    const group = new FormGroup({
      email: new FormControl('', { nonNullable: true }),
      password: new FormControl('', { nonNullable: true, validators: Validators.required }),
    });
    const host = document.createElement('div');
    host.innerHTML = '<input formControlName="email"><input formControlName="password">';
    document.body.appendChild(host);

    focusFirstInvalid(group, host);

    expect(document.activeElement).toBe(host.querySelector('[formControlName="password"]'));
    host.remove();
  });

  it('leaves focus alone when the form is valid', () => {
    const outside = document.createElement('button');
    document.body.appendChild(outside);
    outside.focus();
    const host = document.createElement('div');
    host.innerHTML = '<input formControlName="email">';

    focusFirstInvalid(form(), host);

    expect(document.activeElement).toBe(outside);
    outside.remove();
  });
});
