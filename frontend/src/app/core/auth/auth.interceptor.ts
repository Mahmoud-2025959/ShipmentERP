import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

const AuthorizationHeader = 'Authorization';
const BearerPrefix = 'Bearer ';

/** Adds the JWT to every API call. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthService).token;
  return next(token ? request.clone({ setHeaders: { [AuthorizationHeader]: BearerPrefix + token } }) : request);
};
