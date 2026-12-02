import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { PurchaseRequestStatus } from '../../core/models/enums';
import { CreatedResponse, PagedResult, PurchaseRequestDetails, PurchaseRequestItem, VendorQuotation } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

/** Steps 6–7: purchase requests opened by Operations' events; quotes from contracts and the carrier API; the winner becomes a PO. */
@Component({
  selector: 'app-purchase-requests',
  standalone: true,
  imports: [DataTableComponent, StatusBadgeComponent, HasPermissionDirective],
  template: `
    <div class="page">
      <div class="page-header"><h1>Purchase requests</h1></div>
      <div class="card"><app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="true" (rowClick)="open($event.id)"
            [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" /></div>
      @if (detail(); as d) {
        <div class="card">
          <div class="page-header">
            <h2>{{ d.number }} · shipment {{ d.shipmentNumber }} <app-status-badge [status]="d.status" /></h2>
            @if (d.status === statuses.Open || d.status === statuses.Quoted) {
              <button class="btn" *appCan="permissions.procurementWrite" (click)="requestQuotes(d)">Request carrier quotes</button>
            }
          </div>
          <p class="muted">{{ d.reason }} @if (d.activePurchaseOrderNumber) { · purchase order {{ d.activePurchaseOrderNumber }} }</p>
          <app-data-table [columns]="quotationColumns" [rows]="d.quotations" [clickable]="canSelect(d)" (rowClick)="select(d, $event)"
                          emptyText="No quotations yet – request carrier quotes." />
          @if (canSelect(d)) { <p class="muted">Click a quotation to select it and create the purchase order.</p> }
        </div>
      }
    </div>`
})
export class PurchaseRequestsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly permissions = Permissions;
  protected readonly statuses = PurchaseRequestStatus;
  protected readonly page = signal<PagedResult<PurchaseRequestItem> | null>(null);
  protected readonly detail = signal<PurchaseRequestDetails | null>(null);
  protected readonly columns: Column<PurchaseRequestItem>[] = [
    { key: 'number', header: 'Request' }, { key: 'shipmentNumber', header: 'Shipment' },
    { key: 'status', header: 'Status', kind: ColumnKind.status }, { key: 'quotationCount', header: 'Quotes', kind: ColumnKind.number },
    { key: 'createdAtUtc', header: 'Opened', kind: ColumnKind.dateTime }
  ];
  protected readonly quotationColumns: Column<VendorQuotation>[] = [
    { key: 'vendorName', header: 'Carrier' }, { key: 'amount', header: 'Amount', kind: ColumnKind.money }, { key: 'currency', header: '' },
    { key: 'transitDays', header: 'Transit days', kind: ColumnKind.number }, { key: 'validUntil', header: 'Valid until', kind: ColumnKind.date },
    { key: 'notes', header: 'Source' }, { key: 'isSelected', header: 'Selected', kind: ColumnKind.flag }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<PurchaseRequestItem>>(ApiEndpoints.purchaseRequests, { page }).subscribe(p => this.page.set(p));
  }

  protected open(id: string): void {
    this.api.get<PurchaseRequestDetails>(ApiService.path(ApiEndpoints.purchaseRequests, id)).subscribe(d => this.detail.set(d));
  }

  protected canSelect(d: PurchaseRequestDetails): boolean {
    return d.status === PurchaseRequestStatus.Quoted;
  }

  protected requestQuotes(d: PurchaseRequestDetails): void {
    this.api.post<{ quotationsAdded: number }>(ApiService.path(ApiEndpoints.purchaseRequests, d.id, ApiActions.requestQuotes))
      .subscribe(r => { this.notifications.success(`${r.quotationsAdded} quotations received.`); this.refresh(d.id); });
  }

  protected select(d: PurchaseRequestDetails, quotation: VendorQuotation): void {
    this.api.post<CreatedResponse>(ApiService.path(ApiEndpoints.purchaseRequests, d.id, ApiActions.quotations, quotation.id, ApiActions.select))
      .subscribe(po => { this.notifications.success(`Purchase order ${po.number ?? ''} created – submit it for approval.`); this.refresh(d.id); });
  }

  private refresh(id: string): void {
    this.open(id);
    this.load(this.page()?.page ?? 1);
  }
}
