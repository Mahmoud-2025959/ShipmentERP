import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { ApiEndpoints } from '../api-endpoints';
import { AppRoutes, link } from '../app-routes';
import { AuthResult } from '../models/models';
import { Permission } from '../permissions';

const SessionKey = 'shipment-erp.session';

/** Holds the signed-in user (token, roles, permissions) and persists it for page reloads. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<AuthResult | null>(this.restore());

  readonly user = this.session.asReadonly();
  readonly isAuthenticated = computed(() => {
    const current = this.session();
    return current !== null && new Date(current.expiresAtUtc) > new Date();
  });

  get token(): string | null {
    return this.isAuthenticated() ? this.session()!.accessToken : null;
  }

  login(email: string, password: string): Observable<AuthResult> {
    return this.http.post<AuthResult>(ApiEndpoints.login, { email, password }).pipe(
      tap(result => {
        localStorage.setItem(SessionKey, JSON.stringify(result));
        this.session.set(result);
      }));
  }

  logout(): void {
    localStorage.removeItem(SessionKey);
    this.session.set(null);
    this.router.navigateByUrl(link(AppRoutes.login));
  }

  can(...permissions: Permission[]): boolean {
    const granted = this.session()?.permissions ?? [];
    return permissions.every(p => granted.includes(p));
  }

  private restore(): AuthResult | null {
    const stored = localStorage.getItem(SessionKey);
    return stored ? (JSON.parse(stored) as AuthResult) : null;
  }
}
