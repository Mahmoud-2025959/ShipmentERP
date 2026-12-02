import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiEndpoints } from '../../core/api-endpoints';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { CreatedResponse, CustomerListItem, PagedResult } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

const DefaultCountry = 'Egypt';
const DefaultCreditLimit = 100_000;
const DefaultPaymentTerms = 30;

/** Sales & CRM: customer master data (owned by Sales; other departments only reference the id). */
@Component({
  selector: 'app-customers',
  standalone: true,
  imports: [FormsModule, DataTableComponent, HasPermissionDirective],
  template: `
    <div class="page">
      <div class="page-header"><h1>Customers</h1>
        <div class="actions"><input placeholder="Search name or code" [(ngModel)]="search" (keyup.enter)="load(1)" />
          <button class="btn" (click)="load(1)">Search</button></div></div>
      <div class="card" *appCan="permissions.customersWrite">
        <h2>New customer</h2>
        <div class="form">
          <div class="field"><label>Code</label><input [(ngModel)]="draft.code" /></div>
          <div class="field"><label>Name</label><input [(ngModel)]="draft.name" /></div>
          <div class="field"><label>E-mail</label><input [(ngModel)]="draft.email" /></div>
          <div class="field"><label>Address</label><input [(ngModel)]="draft.line1" /></div>
          <div class="field"><label>City</label><input [(ngModel)]="draft.city" /></div>
          <div class="field"><label>Credit limit</label><input type="number" [(ngModel)]="draft.creditLimit" /></div>
          <div class="field"><label>Payment terms (days)</label><input type="number" [(ngModel)]="draft.paymentTermsDays" /></div>
          <button class="btn btn-primary" (click)="create()">Create</button>
        </div>
      </div>
      <div class="card">
        <app-data-table [columns]="columns" [rows]="page()?.items ?? []" [page]="page()?.page ?? 1"
                        [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" />
      </div>
    </div>`
})
export class CustomersComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly permissions = Permissions;
  protected readonly page = signal<PagedResult<CustomerListItem> | null>(null);
  protected search = '';
  protected draft = this.emptyDraft();
  protected readonly columns: Column<CustomerListItem>[] = [
    { key: 'code', header: 'Code' }, { key: 'name', header: 'Name' }, { key: 'email', header: 'E-mail' },
    { key: 'city', header: 'City' }, { key: 'isActive', header: 'Active', kind: ColumnKind.flag }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<CustomerListItem>>(ApiEndpoints.customers, { search: this.search, page }).subscribe(p => this.page.set(p));
  }

  protected create(): void {
    const d = this.draft;
    this.api.post<CreatedResponse>(ApiEndpoints.customers, {
      code: d.code, name: d.name, email: d.email, billingAddress: { line1: d.line1, city: d.city, country: DefaultCountry },
      creditLimit: d.creditLimit, paymentTermsDays: d.paymentTermsDays
    }).subscribe(() => {
      this.notifications.success(`Customer ${d.code} created.`);
      this.draft = this.emptyDraft();
      this.load(1);
    });
  }

  private emptyDraft() {
    return { code: '', name: '', email: '', line1: '', city: '', creditLimit: DefaultCreditLimit, paymentTermsDays: DefaultPaymentTerms };
  }
}
