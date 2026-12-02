import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DashboardKinds } from '../../core/api-endpoints';
import { AppRoutes, link } from '../../core/app-routes';
import { DashboardFilter, ExecutiveDashboard } from '../../core/models/dashboards';
import { ShipmentMetric, Tone } from '../../core/models/enums';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { FilterBarComponent } from '../../shared/filter-bar.component';
import { count, money, percent } from '../../shared/formatting';
import { KpiCardComponent } from '../../shared/kpi-card.component';
import { DashboardService } from './dashboard.service';
import { ExportButtonsComponent } from './export-buttons.component';

type PendingRow = ExecutiveDashboard['approvals']['pendingByType'][number];

/** Step 16: management's consolidated view – every figure is live and opens the records behind it. */
@Component({
  selector: 'app-executive-dashboard',
  standalone: true,
  imports: [FilterBarComponent, KpiCardComponent, DataTableComponent, ExportButtonsComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div><h1>Executive dashboard</h1><div class="subtitle">Live from the transactional data · click a shipment figure to drill down</div></div>
        <app-export-buttons [kind]="kind" [filter]="filter" />
      </div>
      <app-filter-bar (filterChange)="reload($event)" />
      @if (data(); as d) {
        <h3>Shipments</h3>
        <div class="grid grid-kpi">
          <app-kpi-card label="Total shipments" [value]="count(d.shipments.total)" [drillable]="true" (open)="drill(metrics.All)" />
          <app-kpi-card label="In progress" [value]="count(d.shipments.inProgress)" [drillable]="true" (open)="drill(metrics.InProgress)" />
          <app-kpi-card label="Delivered" [value]="count(d.shipments.delivered)" [tone]="tones.success" [drillable]="true" (open)="drill(metrics.Delivered)" />
          <app-kpi-card label="Delayed" [value]="count(d.shipments.delayed)" [tone]="tones.danger" [drillable]="true" (open)="drill(metrics.Delayed)" />
        </div>
        <h3>Money ({{ d.currency }})</h3>
        <div class="grid grid-kpi">
          <app-kpi-card label="Total revenue" [value]="money(d.profitAndLoss.revenue)" />
          <app-kpi-card label="Total expenses" [value]="money(d.profitAndLoss.totalCosts)" [hint]="'incl. accrued ' + money(d.profitAndLoss.accruedCarrierCosts)" />
          <app-kpi-card label="Estimated profit" [value]="money(d.profitAndLoss.profit)" [tone]="d.profitAndLoss.profit >= 0 ? tones.success : tones.danger"
                        [hint]="'margin ' + percent(d.profitAndLoss.margin)" />
          <app-kpi-card label="Outstanding customer invoices" [value]="money(d.receivables.outstanding)"
                        [hint]="count(d.receivables.openInvoices) + ' open · overdue ' + money(d.receivables.overdue)" [tone]="tones.warning" />
          <app-kpi-card label="Outstanding vendor payables" [value]="money(d.outstandingPayables)" />
        </div>
        <h3>Department KPIs</h3>
        <div class="grid grid-kpi">
          <app-kpi-card label="Sales conversion" [value]="percent(d.departments.sales.conversionRate)"
                        [hint]="d.departments.sales.quotationsConverted + ' of ' + d.departments.sales.quotationsIssued + ' quotations'" />
          <app-kpi-card label="On-time delivery" [value]="percent(d.departments.operations.onTimeRate)"
                        [hint]="'avg ' + d.departments.operations.averageDeliveryDays + ' days'" />
          <app-kpi-card label="Warehouse utilisation" [value]="percent(d.departments.warehouseUtilization)" />
          <app-kpi-card label="POs awaiting approval" [value]="count(d.departments.procurement.purchaseOrdersAwaitingApproval)"
                        [hint]="d.departments.procurement.openPurchaseRequests + ' open purchase requests'" />
          <app-kpi-card label="Active employees" [value]="count(d.departments.workforce.activeEmployees)"
                        [hint]="d.departments.workforce.availableDrivers + ' drivers available'" />
        </div>
        <div class="grid grid-2">
          <div class="card">
            <h2>Approval overview</h2>
            <p class="muted">{{ d.approvals.pending }} pending · {{ d.approvals.approvedInPeriod }} approved · {{ d.approvals.rejectedInPeriod }} rejected in the period</p>
            <app-data-table [columns]="approvalColumns" [rows]="d.approvals.pendingByType" emptyText="Nothing waiting for approval." />
          </div>
          <div class="card">
            <h2>Profit and loss</h2>
            <table class="data"><tbody>
              <tr><td>Revenue</td><td class="num">{{ money(d.profitAndLoss.revenue) }}</td></tr>
              <tr><td>Carrier costs (confirmed)</td><td class="num">{{ money(d.profitAndLoss.carrierCosts) }}</td></tr>
              <tr><td>Carrier costs (accrued)</td><td class="num">{{ money(d.profitAndLoss.accruedCarrierCosts) }}</td></tr>
              <tr><td>Other expenses</td><td class="num">{{ money(d.profitAndLoss.otherExpenses) }}</td></tr>
              <tr><td><strong>Profit</strong></td><td class="num"><strong>{{ money(d.profitAndLoss.profit) }}</strong></td></tr>
            </tbody></table>
          </div>
        </div>
      }
    </div>`
})
export class ExecutiveDashboardComponent implements OnInit {
  private readonly service = inject(DashboardService);
  private readonly router = inject(Router);

  protected readonly kind = DashboardKinds.executive;
  protected readonly metrics = ShipmentMetric;
  protected readonly tones = Tone;
  protected readonly money = money;
  protected readonly percent = percent;
  protected readonly count = count;
  protected readonly data = signal<ExecutiveDashboard | null>(null);
  protected filter: DashboardFilter = {};
  protected readonly approvalColumns: Column<PendingRow>[] = [
    { key: 'documentType', header: 'Document type' },
    { key: 'count', header: 'Waiting', kind: ColumnKind.number },
    { key: 'amount', header: 'Amount', kind: ColumnKind.money }
  ];

  ngOnInit(): void { this.reload({}); }

  protected reload(filter: DashboardFilter): void {
    this.filter = filter;
    this.service.load<ExecutiveDashboard>(this.kind, filter).subscribe(d => this.data.set(d));
  }

  protected drill(metric: ShipmentMetric): void {
    this.router.navigate([link(AppRoutes.dashboards, AppRoutes.drillDown)], { queryParams: { ...this.filter, metric } });
  }
}
