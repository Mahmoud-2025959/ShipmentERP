import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DashboardKinds } from '../../core/api-endpoints';
import { DashboardFilter, OperationsDashboard } from '../../core/models/dashboards';
import { Warehouse } from '../../core/models/models';
import { ChartComponent } from '../../shared/chart.component';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { FilterBarComponent } from '../../shared/filter-bar.component';
import { count, percent } from '../../shared/formatting';
import { KpiCardComponent } from '../../shared/kpi-card.component';
import { DashboardService } from './dashboard.service';
import { ExportButtonsComponent } from './export-buttons.component';

@Component({
  selector: 'app-operations-dashboard',
  standalone: true,
  imports: [FilterBarComponent, KpiCardComponent, ChartComponent, DataTableComponent, ExportButtonsComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Operations dashboard</h1><app-export-buttons [kind]="kind" [filter]="filter" /></div>
      <app-filter-bar (filterChange)="reload($event)" />
      @if (data(); as d) {
        <div class="grid grid-kpi">
          <app-kpi-card label="Delivered" [value]="count(d.delivery.delivered)" />
          <app-kpi-card label="On time" [value]="percent(d.delivery.onTimeRate)" [hint]="d.delivery.late + ' late deliveries'" />
          <app-kpi-card label="Average delivery time" [value]="d.delivery.averageDeliveryDays + ' days'" />
        </div>
        <div class="grid grid-2">
          <div class="card"><h2>Shipments by status</h2>
            <app-chart type="doughnut" [labels]="statusChart().labels" [series]="statusChart().series" /></div>
          <div class="card"><h2>Delayed shipments by carrier</h2>
            <app-chart type="bar" [labels]="carrierChart().labels" [series]="carrierChart().series" /></div>
          <div class="card"><h2>Shipment volume by destination</h2>
            <app-chart type="bar" [labels]="destinationChart().labels" [series]="destinationChart().series" /></div>
          <div class="card"><h2>Warehouse utilisation</h2>
            <app-data-table [columns]="warehouseColumns" [rows]="d.warehouses" /></div>
        </div>
      }
    </div>`
})
export class OperationsDashboardComponent implements OnInit {
  private readonly service = inject(DashboardService);
  protected readonly kind = DashboardKinds.operations;
  protected readonly count = count;
  protected readonly percent = percent;
  protected readonly data = signal<OperationsDashboard | null>(null);
  protected filter: DashboardFilter = {};

  protected readonly statusChart = computed(() => ({
    labels: this.data()?.shipmentsByStatus.map(s => s.status) ?? [],
    series: [{ label: 'Shipments', data: this.data()?.shipmentsByStatus.map(s => s.count) ?? [] }]
  }));
  protected readonly carrierChart = computed(() => ({
    labels: this.data()?.delayedByCarrier.map(c => c.carrierName) ?? [],
    series: [
      { label: 'Delayed now', data: this.data()?.delayedByCarrier.map(c => c.delayedNow) ?? [] },
      { label: 'Late deliveries', data: this.data()?.delayedByCarrier.map(c => c.lateDeliveries) ?? [] }
    ]
  }));
  protected readonly destinationChart = computed(() => ({
    labels: this.data()?.volumeByDestination.map(d => d.city) ?? [],
    series: [{ label: 'Shipments', data: this.data()?.volumeByDestination.map(d => d.shipments) ?? [] }]
  }));
  protected readonly warehouseColumns: Column<Warehouse>[] = [
    { key: 'code', header: 'Warehouse' },
    { key: 'capacityCbm', header: 'Capacity m³', kind: ColumnKind.number },
    { key: 'usedCbm', header: 'Used m³', kind: ColumnKind.number },
    { key: 'utilization', header: 'Utilisation', kind: ColumnKind.percent }
  ];

  ngOnInit(): void { this.reload({}); }

  protected reload(filter: DashboardFilter): void {
    this.filter = filter;
    this.service.load<OperationsDashboard>(this.kind, filter).subscribe(d => this.data.set(d));
  }
}
