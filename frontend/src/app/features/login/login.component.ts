import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

/** Seeded demo users (one per role); all share the demo password. */
const DemoAccounts = [
  { role: 'General manager', email: 'karim.fathy@nileexpress.test' },
  { role: 'Sales agent', email: 'omar.saeed@nileexpress.test' },
  { role: 'Sales manager', email: 'mona.adel@nileexpress.test' },
  { role: 'Operations agent', email: 'sara.nabil@nileexpress.test' },
  { role: 'Operations manager', email: 'hany.mostafa@nileexpress.test' },
  { role: 'Warehouse clerk', email: 'youssef.ali@nileexpress.test' },
  { role: 'Procurement officer', email: 'dina.samir@nileexpress.test' },
  { role: 'Finance officer', email: 'ahmed.gamal@nileexpress.test' },
  { role: 'HR officer', email: 'nour.hassan@nileexpress.test' },
  { role: 'Administrator', email: 'tarek.ibrahim@nileexpress.test' }
];
const DemoPassword = 'Passw0rd!';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule],
  styles: [`
    .wrap { min-height: 100vh; display: grid; place-items: center; padding: 24px; }
    .box { width: 100%; max-width: 420px; display: flex; flex-direction: column; gap: 14px; }
    .brand { font-size: 20px; font-weight: 700; color: var(--color-primary); }`],
  template: `
    <div class="wrap">
      <form class="card box" (ngSubmit)="login()">
        <div class="brand">ShipmentERP</div>
        <div class="muted">Nile Express Logistics</div>
        <div class="field"><label>Demo user</label>
          <select name="demo" [(ngModel)]="email">@for (a of accounts; track a.email) { <option [value]="a.email">{{ a.role }} – {{ a.email }}</option> }</select></div>
        <div class="field"><label>E-mail</label><input name="email" [(ngModel)]="email" autocomplete="username" /></div>
        <div class="field"><label>Password</label><input name="password" type="password" [(ngModel)]="password" autocomplete="current-password" /></div>
        @if (failed()) { <div class="badge danger">E-mail or password is not correct.</div> }
        <button class="btn btn-primary" type="submit" [disabled]="busy()">Sign in</button>
      </form>
    </div>`
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly accounts = DemoAccounts;
  protected email = DemoAccounts[0].email;
  protected password = DemoPassword;
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);

  protected login(): void {
    this.busy.set(true);
    this.failed.set(false);
    this.auth.login(this.email, this.password).subscribe({
      next: () => this.router.navigateByUrl('/'),
      error: () => { this.failed.set(true); this.busy.set(false); }
    });
  }
}
