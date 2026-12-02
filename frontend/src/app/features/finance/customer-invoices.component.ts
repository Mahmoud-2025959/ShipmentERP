import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { CustomerInvoiceStatus } from '../../core/models/enums';
import { CustomerInvoice, PagedResult } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { fullPayment } from './payment-form';

const OpenStatuses: string[] = [CustomerInvoiceStatus.Issued, CustomerInvoiceStatus.PartiallyPaid];

/** Step 14: invoices are issued automatically when a shipment is delivered; Finance records the payments. */
@Component({
  selector: 'app-customer-invoices',
  standalone: true,
  imports: [FormsModule, DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Customer invoices</h1>
        <div class="actions">
          <label><input type="checkbox" [(ngModel)]="overdueOnly" (change)="load(1)" /> Overdue only</label>
          <span class="muted">{{ canPay ? 'Click an open invoice to record full payment.' : '' }}</span>
        </div></div>
      <div class="card"><app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="canPay" (rowClick)="pay($event)"
            [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" /></div>
    </div>`
})
export class CustomerInvoicesComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly canPay = inject(AuthService).can(Permissions.financeWrite);
  protected readonly page = signal<PagedResult<CustomerInvoice> | null>(null);
  protected overdueOnly = false;
  protected readonly columns: Column<CustomerInvoice>[] = [
    { key: 'number', header: 'Invoice' }, { key: 'customerName', header: 'Customer' }, { key: 'shipmentNumber', header: 'Shipment' },
    { key: 'total', header: 'Total', kind: ColumnKind.money }, { key: 'outstanding', header: 'Outstanding', kind: ColumnKind.money },
    { key: 'invoiceDate', header: 'Date', kind: ColumnKind.date }, { key: 'dueDate', header: 'Due', kind: ColumnKind.date },
    { key: 'status', header: 'Status', kind: ColumnKind.status }, { key: 'isOverdue', header: 'Overdue', kind: ColumnKind.flag }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<CustomerInvoice>>(ApiEndpoints.customerInvoices, { overdueOnly: this.overdueOnly || null, page })
      .subscribe(p => this.page.set(p));
  }

  protected pay(invoice: CustomerInvoice): void {
    if (!OpenStatuses.includes(invoice.status)) return;
    this.api.post(ApiService.path(ApiEndpoints.customerInvoices, invoice.id, ApiActions.payments),
      fullPayment(invoice.outstanding, invoice.currency, invoice.number)).subscribe(() => {
        this.notifications.success(`Payment recorded for ${invoice.number}.`);
        this.load(this.page()?.page ?? 1);
      });
  }
}
