import type { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Toasts } from '@app/ui/toasts';
import { tap } from 'rxjs';
import { LoginStatus } from './login-status';

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const toasts = inject(Toasts);
  const login = inject(LoginStatus);
  return next(request).pipe(
    tap({
      error: (error: HttpErrorResponse) => {
        if (error.status === 401) {
          login.isMissing.set(true);
        } else {
          toasts.error(describe(error));
        }
      },
    }),
  );
};

interface Problem {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Requests that expect text get their errors as text too. */
function readProblem({ error, headers }: HttpErrorResponse): Problem | null {
  const isUnread = typeof error === 'string' && headers.get('Content-Type')?.includes('json');
  return isUnread ? JSON.parse(error) : error;
}

function describe(response: HttpErrorResponse): string {
  if (response.status === 0) {
    return "Can't reach the server.";
  }

  const problem = readProblem(response);
  const invalidFields = Object.values(problem?.errors ?? {}).flat();
  return invalidFields.length > 0 ? invalidFields.join('\n') : (problem?.detail ?? problem?.title ?? response.message);
}
