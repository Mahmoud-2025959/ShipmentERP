import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { VendorInvoiceStatus } from '../../core/models/enums';
import { PagedResult, VendorInvoice } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { fullPayment } from './payment-form';

const PayableStatuses: string[] = [VendorInvoiceStatus.Approved, VendorInvoiceStatus.PartiallyPaid];

/** Step 15: carrier bills recorded by Procurement, approved by Finance (policy), then paid here. */
@Component({
  selector: 'app-vendor-invoices',
  standalone: true,
  imports: [DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Vendor invoices</h1>
        <span class="muted">{{ canPay ? 'Click an approved invoice to pay it.' : '' }}</span></div>
      <div class="card"><app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="canPay" (rowClick)="pay($event)"
            [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" /></div>
    </div>`
})
export class VendorInvoicesComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly canPay = inject(AuthService).can(Permissions.financeWrite);
  protected readonly page = signal<PagedResult<VendorInvoice> | null>(null);
  protected readonly columns: Column<VendorInvoice>[] = [
    { key: 'number', header: 'Invoice' }, { key: 'vendorName', header: 'Carrier' }, { key: 'vendorReference', header: 'Their ref.' },
    { key: 'purchaseOrderNumber', header: 'PO' }, { key: 'shipmentNumber', header: 'Shipment' },
    { key: 'total', header: 'Total', kind: ColumnKind.money }, { key: 'outstanding', header: 'Outstanding', kind: ColumnKind.money },
    { key: 'dueDate', header: 'Due', kind: ColumnKind.date }, { key: 'status', header: 'Status', kind: ColumnKind.status },
    { key: 'pendingApprovalRole', header: 'Waiting for' }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<VendorInvoice>>(ApiEndpoints.vendorInvoices, { page }).subscribe(p => this.page.set(p));
  }

  protected pay(invoice: VendorInvoice): void {
    if (!PayableStatuses.includes(invoice.status)) return;
    this.api.post(ApiService.path(ApiEndpoints.vendorInvoices, invoice.id, ApiActions.payments),
      fullPayment(invoice.outstanding, invoice.currency, invoice.number)).subscribe(() => {
        this.notifications.success(`Paid ${invoice.number}.`);
        this.load(this.page()?.page ?? 1);
      });
  }
}
