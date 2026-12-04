import { HttpErrorResponse } from '@angular/common/http';

export function getApiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong. Please try again.';
  }

  if (error.status === 0) {
    return 'Cannot reach the API. Make sure CARManagement.Api is running at https://localhost:7249.';
  }

  const body = asRecord(error.error);
  const validationErrors = asRecord(body?.['errors']);
  if (validationErrors) {
    const messages = Object.values(validationErrors)
      .flatMap((value) => (Array.isArray(value) ? value : [value]))
      .filter((value): value is string => typeof value === 'string');
    if (messages.length) {
      return messages.join(' ');
    }
  }

  if (error.status >= 500) {
    return 'The service could not complete your request. Please try again.';
  }

  if (typeof body?.['title'] === 'string') {
    return body['title'];
  }

  if (typeof body?.['detail'] === 'string') {
    return body['detail'];
  }

  return `Request failed with status ${error.status}.`;
}

function asRecord(value: unknown): Record<string, unknown> | null {
  return typeof value === 'object' && value !== null
    ? (value as Record<string, unknown>)
    : null;
}
