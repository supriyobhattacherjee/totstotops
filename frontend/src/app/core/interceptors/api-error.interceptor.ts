import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ApiErrorService } from '../services/api-error.service';

interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

export const apiErrorInterceptor: HttpInterceptorFn = (request, next) => {
  const errors = inject(ApiErrorService);
  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const problem = error.error as ProblemDetails | null;
        const validationDetail = problem?.errors
          ? Object.values(problem.errors).flat().join(' ')
          : '';
        errors.report({
          title: problem?.title ?? `Request failed (${error.status || 'network error'})`,
          detail: problem?.detail || validationDetail || error.message,
        });
      } else {
        errors.report({ title: 'Request failed', detail: 'An unexpected client error occurred.' });
      }
      return throwError(() => error);
    }),
  );
};
