import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiEndpoints } from '../../core/api-endpoints';
import { AppRoutes, link } from '../../core/app-routes';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { CreatedResponse, PagedResult, SalesOrder } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

const ConfirmedStatus = 'Confirmed';
const DefaultTransitDays = 2;
const DayMs = 86_400_000;

/** Sales orders (created automatically from approved quotations). Operations turns a confirmed order into a shipment (step 4). */
@Component({
  selector: 'app-sales-orders',
  standalone: true,
  imports: [DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Sales orders</h1>
        <span class="muted">{{ canShip ? 'Click a confirmed order to create its shipment.' : '' }}</span></div>
      <div class="card">
        <app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="canShip" (rowClick)="ship($event)"
                        [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" />
      </div>
    </div>`
})
export class SalesOrdersComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  protected readonly canShip = inject(AuthService).can(Permissions.shipmentsWrite);
  protected readonly page = signal<PagedResult<SalesOrder> | null>(null);
  protected readonly columns: Column<SalesOrder>[] = [
    { key: 'number', header: 'Order' }, { key: 'quotationNumber', header: 'Quotation' }, { key: 'customerName', header: 'Customer' },
    { key: 'total', header: 'Total', kind: ColumnKind.money }, { key: 'status', header: 'Status', kind: ColumnKind.status },
    { key: 'shipmentNumber', header: 'Shipment' }, { key: 'createdAtUtc', header: 'Created', kind: ColumnKind.dateTime }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<SalesOrder>>(ApiEndpoints.salesOrders, { page }).subscribe(p => this.page.set(p));
  }

  protected ship(order: SalesOrder): void {
    if (order.shipmentId) {
      this.router.navigateByUrl(link(AppRoutes.shipments, order.shipmentId));
      return;
    }
    if (order.status !== ConfirmedStatus) return;
    const delivery = new Date(Date.now() + DefaultTransitDays * DayMs).toISOString().slice(0, 10);
    this.api.post<CreatedResponse>(ApiEndpoints.shipments, { salesOrderId: order.id, plannedDeliveryDate: delivery })
      .subscribe(created => {
        this.notifications.success(`Shipment ${created.number ?? ''} created.`);
        this.router.navigateByUrl(link(AppRoutes.shipments, created.id));
      });
  }
}
