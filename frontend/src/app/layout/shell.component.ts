import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { NotificationService } from '../core/http/notification.service';
import { Navigation } from './navigation';

/** Application frame: department navigation filtered by permission, user box, toasts. */
@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  styles: [`
    .frame { display: grid; grid-template-columns: 240px 1fr; min-height: 100vh; }
    nav { background: var(--color-sidebar); color: var(--color-sidebar-text); padding: 16px 0; overflow-y: auto; }
    .brand { color: #fff; font-weight: 700; font-size: 17px; padding: 0 20px 16px; }
    .group { padding: 8px 20px 2px; font-size: 11px; text-transform: uppercase; letter-spacing: .06em; color: #7f8ea8; }
    nav a { display: block; padding: 7px 20px; color: var(--color-sidebar-text); }
    nav a:hover { background: rgba(255,255,255,.06); text-decoration: none; }
    nav a.active { background: rgba(29,95,209,.35); color: #fff; }
    header { display: flex; justify-content: flex-end; align-items: center; gap: 12px; padding: 10px 24px; background: #fff; border-bottom: 1px solid var(--color-border); }
    .toasts { position: fixed; right: 20px; bottom: 20px; display: flex; flex-direction: column; gap: 8px; z-index: 10; }
    .toast { min-width: 260px; max-width: 420px; padding: 10px 14px; border-radius: 8px; cursor: pointer; box-shadow: var(--shadow); }`],
  template: `
    <div class="frame">
      <nav>
        <div class="brand">ShipmentERP</div>
        @for (group of groups(); track group.title) {
          <div class="group">{{ group.title }}</div>
          @for (item of group.items; track item.url) { <a [routerLink]="item.url" routerLinkActive="active">{{ item.label }}</a> }
        }
      </nav>
      <main>
        <header>
          <span>{{ auth.user()?.fullName }}</span>
          <span class="muted">{{ auth.user()?.roles?.join(', ') }}</span>
          <button class="btn btn-sm" (click)="auth.logout()">Sign out</button>
        </header>
        <router-outlet />
      </main>
    </div>
    <div class="toasts">
      @for (t of notifications.toasts(); track t.id) {
        <div class="toast badge" [class]="'toast badge ' + t.tone" (click)="notifications.dismiss(t.id)">{{ t.text }}</div>
      }
    </div>`
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);
  protected readonly notifications = inject(NotificationService);
  protected readonly groups = computed(() => {
    this.auth.user();
    return Navigation
      .map(group => ({ ...group, items: group.items.filter(item => this.auth.can(item.permission)) }))
      .filter(group => group.items.length > 0);
  });
}
