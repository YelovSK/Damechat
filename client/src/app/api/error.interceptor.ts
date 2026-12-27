import type { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { ErrorService } from './error.service';

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const errors = inject(ErrorService);
  return next(request).pipe(tap({ error: (error: HttpErrorResponse) => errors.show(describe(error)) }));
};

function describe(response: HttpErrorResponse): string {
  if (response.status === 0) {
    return "Can't reach the server.";
  }

  const problem = response.error as { title?: string; detail?: string; errors?: Record<string, string[]> } | null;
  const invalidFields = Object.values(problem?.errors ?? {}).flat();
  return invalidFields.length > 0 ? invalidFields.join('\n') : (problem?.detail ?? problem?.title ?? response.message);
}
