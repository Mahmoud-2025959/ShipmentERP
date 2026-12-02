import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { PurchaseOrderStatus } from '../../core/models/enums';
import { PagedResult, PurchaseOrder, SubmitResult } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

/** Step 8: draft purchase orders are submitted; the approval policy decides who approves. */
@Component({
  selector: 'app-purchase-orders',
  standalone: true,
  imports: [DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Purchase orders</h1>
        <span class="muted">{{ canWrite ? 'Click a draft order to submit it for approval.' : '' }}</span></div>
      <div class="card"><app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="canWrite" (rowClick)="submit($event)"
            [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" /></div>
    </div>`
})
export class PurchaseOrdersComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly canWrite = inject(AuthService).can(Permissions.procurementWrite);
  protected readonly page = signal<PagedResult<PurchaseOrder> | null>(null);
  protected readonly columns: Column<PurchaseOrder>[] = [
    { key: 'number', header: 'Order' }, { key: 'vendorName', header: 'Carrier' }, { key: 'shipmentNumber', header: 'Shipment' },
    { key: 'amount', header: 'Amount', kind: ColumnKind.money }, { key: 'status', header: 'Status', kind: ColumnKind.status },
    { key: 'pendingApprovalRole', header: 'Waiting for' }, { key: 'createdAtUtc', header: 'Created', kind: ColumnKind.dateTime }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<PurchaseOrder>>(ApiEndpoints.purchaseOrders, { page }).subscribe(p => this.page.set(p));
  }

  protected submit(order: PurchaseOrder): void {
    if (order.status !== PurchaseOrderStatus.Draft) return;
    this.api.post<SubmitResult>(ApiService.path(ApiEndpoints.purchaseOrders, order.id, ApiActions.submit)).subscribe(r => {
      this.notifications.success(r.autoApproved ? 'Approved automatically.' : `Sent to ${r.requiredRole} for approval.`);
      this.load(this.page()?.page ?? 1);
    });
  }
}
