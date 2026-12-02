import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { Navigation } from './navigation';

/** Lands each user on the first screen their role can use (e.g. a warehouse clerk on Warehouses). */
export const homeRedirect: CanActivateFn = () => {
  const auth = inject(AuthService);
  const first = Navigation.flatMap(g => g.items).find(item => auth.can(item.permission));
  return first ? inject(Router).parseUrl(first.url) : false;
};
