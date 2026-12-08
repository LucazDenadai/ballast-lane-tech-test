import { HttpErrorResponse } from '@angular/common/http';
import { toApiError } from './api-error';

describe('toApiError', () => {
  it('maps a ValidationProblemDetails to field errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: { email: ['Enter a valid email address.'] },
      },
    });

    expect(toApiError(error)).toEqual({
      message: 'One or more validation errors occurred.',
      fields: { email: ['Enter a valid email address.'] },
    });
  });

  it('prefers the ProblemDetails detail as the message', () => {
    const error = new HttpErrorResponse({
      status: 409,
      error: { title: 'Conflict', detail: 'This email is already registered.' },
    });

    expect(toApiError(error)).toEqual({ message: 'This email is already registered.', fields: {} });
  });

  it('gives a friendly message when the API cannot be reached', () => {
    expect(toApiError(new HttpErrorResponse({ status: 0 })).message).toBe(
      'The server cannot be reached. Please try again later.',
    );
  });

  it('gives a generic message for anything else', () => {
    expect(toApiError(new Error('boom'))).toEqual({
      message: 'Something went wrong. Please try again.',
      fields: {},
    });
  });
});
