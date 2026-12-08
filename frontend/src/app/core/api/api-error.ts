import { HttpErrorResponse } from '@angular/common/http';

/** What a screen shows for a failed call: one message, plus per-field messages from a ValidationProblemDetails. */
export interface ApiError {
  message: string;
  fields: Record<string, string[]>;
}

interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

const UNREACHABLE = 'The server cannot be reached. Please try again later.';
const GENERIC = 'Something went wrong. Please try again.';

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { message: GENERIC, fields: {} };
  }
  if (error.status === 0) {
    return { message: UNREACHABLE, fields: {} };
  }
  const problem = (error.error ?? {}) as ProblemDetails;
  return { message: problem.detail ?? problem.title ?? GENERIC, fields: problem.errors ?? {} };
}
