import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DashboardKinds } from '../../core/api-endpoints';
import { DashboardFilter, VendorDashboard, VendorPerformance } from '../../core/models/dashboards';
import { ChartComponent } from '../../shared/chart.component';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { FilterBarComponent } from '../../shared/filter-bar.component';
import { DashboardService } from './dashboard.service';
import { ExportButtonsComponent } from './export-buttons.component';

const PercentMultiplier = 100;

@Component({
  selector: 'app-vendor-dashboard',
  standalone: true,
  imports: [FilterBarComponent, ChartComponent, DataTableComponent, ExportButtonsComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Vendor dashboard</h1><app-export-buttons [kind]="kind" [filter]="filter" /></div>
      <app-filter-bar (filterChange)="reload($event)" />
      @if (data(); as d) {
        <div class="grid grid-2">
          <div class="card"><h2>On-time delivery rate (%)</h2>
            <app-chart type="bar" [labels]="onTime().labels" [series]="onTime().series" /></div>
          <div class="card"><h2>Carrier costs ({{ d.currency }})</h2>
            <app-chart type="bar" [labels]="costs().labels" [series]="costs().series" /></div>
        </div>
        <div class="card"><h2>Vendor performance</h2>
          <app-data-table [columns]="columns" [rows]="d.vendors" /></div>
      }
    </div>`
})
export class VendorDashboardComponent implements OnInit {
  private readonly service = inject(DashboardService);
  protected readonly kind = DashboardKinds.vendors;
  protected readonly data = signal<VendorDashboard | null>(null);
  protected filter: DashboardFilter = {};

  protected readonly onTime = computed(() => ({
    labels: this.data()?.vendors.map(v => v.name) ?? [],
    series: [{ label: 'On time %', data: this.data()?.vendors.map(v => v.onTimeRate * PercentMultiplier) ?? [] }]
  }));
  protected readonly costs = computed(() => ({
    labels: this.data()?.vendors.map(v => v.name) ?? [],
    series: [
      { label: 'Confirmed', data: this.data()?.vendors.map(v => v.confirmedCost) ?? [] },
      { label: 'Accrued', data: this.data()?.vendors.map(v => v.accruedCost) ?? [] }
    ]
  }));
  protected readonly columns: Column<VendorPerformance>[] = [
    { key: 'code', header: 'Code' },
    { key: 'name', header: 'Carrier' },
    { key: 'shipments', header: 'Shipments', kind: ColumnKind.number },
    { key: 'delivered', header: 'Delivered', kind: ColumnKind.number },
    { key: 'lateDeliveries', header: 'Late', kind: ColumnKind.number },
    { key: 'onTimeRate', header: 'On time', kind: ColumnKind.percent },
    { key: 'delayedNow', header: 'Delayed now', kind: ColumnKind.number },
    { key: 'confirmedCost', header: 'Confirmed cost', kind: ColumnKind.money },
    { key: 'accruedCost', header: 'Accrued cost', kind: ColumnKind.money },
    { key: 'qualityScore', header: 'Quality (1–5)', kind: ColumnKind.number }
  ];

  ngOnInit(): void { this.reload({}); }

  protected reload(filter: DashboardFilter): void {
    this.filter = filter;
    this.service.load<VendorDashboard>(this.kind, filter).subscribe(d => this.data.set(d));
  }
}
