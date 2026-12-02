import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { NotificationService } from './notification.service';

const Messages = {
  forbidden: 'You do not have permission for this action.',
  unexpected: 'Something went wrong. Please try again.'
};

interface ProblemDetails { title?: string; detail?: string; errors?: Record<string, string[]>; }

/** Turns RFC 7807 problem details from the API into readable messages; a 401 ends the session. */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const notifications = inject(NotificationService);
  const auth = inject(AuthService);

  return next(request).pipe(catchError((error: HttpErrorResponse) => {
    if (error.status === HttpStatusCode.Unauthorized && auth.isAuthenticated()) {
      auth.logout();
    } else if (error.status === HttpStatusCode.Forbidden) {
      notifications.error(Messages.forbidden);
    } else if (error.status !== HttpStatusCode.Unauthorized) {
      notifications.error(describe(error.error as ProblemDetails | null));
    }
    return throwError(() => error);
  }));
};

function describe(problem: ProblemDetails | null): string {
  if (problem?.errors) {
    return Object.values(problem.errors).flat().join(' ');
  }
  return problem?.detail ?? problem?.title ?? Messages.unexpected;
}
