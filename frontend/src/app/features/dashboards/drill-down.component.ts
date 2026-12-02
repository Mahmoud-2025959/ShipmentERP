import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AppRoutes, link } from '../../core/app-routes';
import { DashboardFilter, DashboardShipment } from '../../core/models/dashboards';
import { ShipmentMetric } from '../../core/models/enums';
import { PagedResult } from '../../core/models/models';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { DashboardService } from './dashboard.service';

const MetricParam = 'metric';

/** The shipments behind a dashboard figure – same filter, so the count equals the figure that was clicked. */
@Component({
  selector: 'app-drill-down',
  standalone: true,
  imports: [DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div><h1>{{ metric }} shipments</h1><div class="subtitle">{{ result()?.totalCount ?? 0 }} records · click a row for the full shipment</div></div>
        <button class="btn" (click)="back()">Back to dashboard</button>
      </div>
      <div class="card">
        <app-data-table [columns]="columns" [rows]="result()?.items ?? []" [clickable]="true" (rowClick)="open($event)"
                        [page]="result()?.page ?? 1" [totalPages]="result()?.totalPages ?? 1" (pageChange)="load($event)" />
      </div>
    </div>`
})
export class DrillDownComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(DashboardService);

  protected metric: ShipmentMetric = ShipmentMetric.All;
  protected filter: DashboardFilter = {};
  protected readonly result = signal<PagedResult<DashboardShipment> | null>(null);
  protected readonly columns: Column<DashboardShipment>[] = [
    { key: 'number', header: 'Shipment' },
    { key: 'customerName', header: 'Customer' },
    { key: 'originCity', header: 'From' },
    { key: 'destinationCity', header: 'To' },
    { key: 'status', header: 'Status', kind: ColumnKind.status },
    { key: 'plannedDeliveryDate', header: 'Planned delivery', kind: ColumnKind.date },
    { key: 'carrierName', header: 'Carrier' },
    { key: 'revenue', header: 'Revenue', kind: ColumnKind.money },
    { key: 'carrierCost', header: 'Carrier cost', kind: ColumnKind.money }
  ];

  ngOnInit(): void {
    const params = { ...this.route.snapshot.queryParams };
    this.metric = (params[MetricParam] as ShipmentMetric) ?? ShipmentMetric.All;
    delete params[MetricParam];
    this.filter = params as DashboardFilter;
    this.load(1);
  }

  protected load(page: number): void {
    this.service.drillDown(this.metric, this.filter, page).subscribe(r => this.result.set(r));
  }

  protected open(row: DashboardShipment): void {
    this.router.navigateByUrl(link(AppRoutes.shipments, row.id));
  }

  protected back(): void {
    this.router.navigateByUrl(link(AppRoutes.dashboards, AppRoutes.executive));
  }
}
