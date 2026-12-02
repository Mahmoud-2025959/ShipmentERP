import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DashboardKinds } from '../../core/api-endpoints';
import { DashboardFilter, FinanceDashboard } from '../../core/models/dashboards';
import { Tone } from '../../core/models/enums';
import { ChartComponent } from '../../shared/chart.component';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { FilterBarComponent } from '../../shared/filter-bar.component';
import { money, monthLabel, percent } from '../../shared/formatting';
import { KpiCardComponent } from '../../shared/kpi-card.component';
import { DashboardService } from './dashboard.service';
import { ExportButtonsComponent } from './export-buttons.component';

type CustomerRow = FinanceDashboard['revenueByCustomer'][number];

@Component({
  selector: 'app-finance-dashboard',
  standalone: true,
  imports: [FilterBarComponent, KpiCardComponent, ChartComponent, DataTableComponent, ExportButtonsComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Finance dashboard</h1><app-export-buttons [kind]="kind" [filter]="filter" /></div>
      <app-filter-bar (filterChange)="reload($event)" />
      @if (data(); as d) {
        <div class="grid grid-kpi">
          <app-kpi-card label="Revenue" [value]="money(d.profitAndLoss.revenue, d.currency)" />
          <app-kpi-card label="Costs" [value]="money(d.profitAndLoss.totalCosts, d.currency)" />
          <app-kpi-card label="Profit" [value]="money(d.profitAndLoss.profit, d.currency)" [hint]="'margin ' + percent(d.profitAndLoss.margin)"
                        [tone]="d.profitAndLoss.profit >= 0 ? tones.success : tones.danger" />
          <app-kpi-card label="Receivables" [value]="money(d.receivables.outstanding, d.currency)" [hint]="d.receivables.openInvoices + ' open invoices'" />
          <app-kpi-card label="Payables" [value]="money(d.outstandingPayables, d.currency)" />
        </div>
        <div class="grid grid-2">
          <div class="card"><h2>Revenue, expenses and profit by month</h2>
            <app-chart type="bar" [labels]="monthly().labels" [series]="monthly().series" /></div>
          <div class="card"><h2>Receivables aging</h2>
            <app-chart type="bar" [labels]="agingLabels" [series]="aging()" /></div>
          <div class="card"><h2>Revenue by customer</h2>
            <app-data-table [columns]="customerColumns" [rows]="d.revenueByCustomer" /></div>
          <div class="card"><h2>Expenses by category</h2>
            <app-chart type="doughnut" [labels]="categories().labels" [series]="categories().series" /></div>
        </div>
      }
    </div>`
})
export class FinanceDashboardComponent implements OnInit {
  private readonly service = inject(DashboardService);
  protected readonly kind = DashboardKinds.finance;
  protected readonly tones = Tone;
  protected readonly money = money;
  protected readonly percent = percent;
  protected readonly data = signal<FinanceDashboard | null>(null);
  protected filter: DashboardFilter = {};
  protected readonly agingLabels = ['Current', '1–30 days', '31–60 days', '> 60 days'];

  protected readonly monthly = computed(() => {
    const months = this.data()?.byMonth ?? [];
    return {
      labels: months.map(m => monthLabel(m.year, m.month)),
      series: [
        { label: 'Revenue', data: months.map(m => m.revenue) },
        { label: 'Expenses', data: months.map(m => m.expenses) },
        { label: 'Profit', data: months.map(m => m.profit) }
      ]
    };
  });
  protected readonly aging = computed(() => {
    const r = this.data()?.receivables;
    return [{ label: 'Outstanding', data: r ? [r.current, r.overdue1To30, r.overdue31To60, r.overdueOver60] : [] }];
  });
  protected readonly categories = computed(() => ({
    labels: this.data()?.expensesByCategory.map(c => c.category) ?? [],
    series: [{ label: 'Expenses', data: this.data()?.expensesByCategory.map(c => c.amount) ?? [] }]
  }));
  protected readonly customerColumns: Column<CustomerRow>[] = [
    { key: 'customerName', header: 'Customer' },
    { key: 'invoices', header: 'Invoices', kind: ColumnKind.number },
    { key: 'revenue', header: 'Revenue', kind: ColumnKind.money }
  ];

  ngOnInit(): void { this.reload({}); }

  protected reload(filter: DashboardFilter): void {
    this.filter = filter;
    this.service.load<FinanceDashboard>(this.kind, filter).subscribe(d => this.data.set(d));
  }
}
