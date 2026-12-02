import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AppRoutes, link } from '../app-routes';
import { Permission } from '../permissions';
import { AuthService } from './auth.service';

/** Route data key holding the permissions a route needs. */
export const RequiredPermissions = 'permissions';

/** Signed-in users only; optionally checks the route's required permissions (the API checks them again). */
export const permissionGuard: CanActivateFn = route => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.isAuthenticated()) {
    return router.parseUrl(link(AppRoutes.login));
  }
  const required = (route.data[RequiredPermissions] as Permission[] | undefined) ?? [];
  return auth.can(...required) ? true : router.parseUrl('/');
};
