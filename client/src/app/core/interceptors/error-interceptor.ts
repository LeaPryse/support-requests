import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';
import { ProblemDetails } from '../models';

const NETWORK_ERROR_MESSAGE = 'לא ניתן להתחבר לשרת';
const GENERIC_ERROR_MESSAGE = 'אירעה שגיאה בלתי צפויה. נסו שוב מאוחר יותר.';

/**
 * Shows every failed API call in a snackbar and re-throws the error so callers
 * can still react (e.g. stop a loading indicator, keep a dialog open).
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const snackBar = inject(MatSnackBar);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        snackBar.open(toMessage(error), 'סגור', {
          duration: 6000,
          direction: 'rtl',
          panelClass: 'error-snackbar',
        });
      }
      return throwError(() => error);
    }),
  );
};

/** detail -> first message in errors -> title -> generic Hebrew message. */
export function toMessage(error: HttpErrorResponse): string {
  if (error.status === 0) {
    return NETWORK_ERROR_MESSAGE;
  }
  // Server errors carry technical (English) details - show a friendly Hebrew message instead.
  if (error.status === 500) {
    return GENERIC_ERROR_MESSAGE;
  }

  const problem = asProblemDetails(error.error);
  if (problem) {
    if (isNonEmptyString(problem.detail)) {
      return problem.detail;
    }
    if (problem.errors) {
      for (const messages of Object.values(problem.errors)) {
        const first = Array.isArray(messages) ? messages.find(isNonEmptyString) : undefined;
        if (first) {
          return first;
        }
      }
    }
    if (isNonEmptyString(problem.title)) {
      return problem.title;
    }
  }

  // The dev proxy answers 502/504 with a non-JSON body when the API is down.
  if (error.status === 502 || error.status === 503 || error.status === 504) {
    return NETWORK_ERROR_MESSAGE;
  }
  return GENERIC_ERROR_MESSAGE;
}

function asProblemDetails(body: unknown): ProblemDetails | null {
  if (typeof body === 'string') {
    try {
      body = JSON.parse(body) as unknown;
    } catch {
      return null;
    }
  }
  return body !== null && typeof body === 'object' ? (body as ProblemDetails) : null;
}

function isNonEmptyString(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0;
}
