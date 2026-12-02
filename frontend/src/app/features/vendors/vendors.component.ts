import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { ApiService } from '../../core/http/api.service';
import { VendorPerformance } from '../../core/models/dashboards';
import { VendorType } from '../../core/models/enums';
import { Vendor, VendorContract, VendorServiceRate } from '../../core/models/models';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { count, money, percent } from '../../shared/formatting';
import { KpiCardComponent } from '../../shared/kpi-card.component';

/** Vendor & partner management: vendors, their contracts and route rates, and carrier performance. */
@Component({
  selector: 'app-vendors',
  standalone: true,
  imports: [DataTableComponent, KpiCardComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Vendors</h1><span class="muted">Click a vendor for its contracts and performance.</span></div>
      <div class="card"><app-data-table [columns]="columns" [rows]="vendors()" [clickable]="true" (rowClick)="select($event)" /></div>
      @if (selected(); as v) {
        @if (performance(); as p) {
          <div class="grid grid-kpi">
            <app-kpi-card label="Shipments" [value]="count(p.shipments)" />
            <app-kpi-card label="On time" [value]="percent(p.onTimeRate)" [hint]="p.lateDeliveries + ' late'" />
            <app-kpi-card label="Delayed now" [value]="count(p.delayedNow)" />
            <app-kpi-card label="Cost" [value]="money(p.confirmedCost + p.accruedCost)" [hint]="'accrued ' + money(p.accruedCost)" />
            <app-kpi-card label="Quality (1–5)" [value]="p.qualityScore ?? '–'" [hint]="p.evaluations + ' evaluations'" />
          </div>
        }
        @for (c of contracts(); track c.id) {
          <div class="card">
            <h2>{{ c.number }} · {{ c.startDate }} → {{ c.endDate }} · {{ c.isEffective ? 'effective' : c.status }}</h2>
            <p class="muted">Payment terms {{ c.paymentTermsDays }} days · {{ c.currency }}</p>
            <app-data-table [columns]="rateColumns" [rows]="c.rates" />
          </div>
        } @empty { <div class="card muted">No contracts for {{ v.name }}.</div> }
      }
    </div>`
})
export class VendorsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly count = count;
  protected readonly money = money;
  protected readonly percent = percent;
  protected readonly vendors = signal<Vendor[]>([]);
  protected readonly selected = signal<Vendor | null>(null);
  protected readonly contracts = signal<VendorContract[]>([]);
  protected readonly performance = signal<VendorPerformance | null>(null);
  protected readonly columns: Column<Vendor>[] = [
    { key: 'code', header: 'Code' }, { key: 'name', header: 'Name' }, { key: 'type', header: 'Type' },
    { key: 'status', header: 'Status', kind: ColumnKind.status }, { key: 'city', header: 'City' }, { key: 'email', header: 'E-mail' }
  ];
  protected readonly rateColumns: Column<VendorServiceRate>[] = [
    { key: 'originCity', header: 'From' }, { key: 'destinationCity', header: 'To' }, { key: 'ratePerKg', header: 'Rate / kg', kind: ColumnKind.money },
    { key: 'minimumCharge', header: 'Minimum', kind: ColumnKind.money }, { key: 'transitDays', header: 'Transit days', kind: ColumnKind.number }
  ];

  ngOnInit(): void {
    this.api.get<Vendor[]>(ApiEndpoints.vendors).subscribe(v => this.vendors.set(v));
  }

  protected select(vendor: Vendor): void {
    this.selected.set(vendor);
    this.performance.set(null);
    this.api.get<VendorContract[]>(ApiEndpoints.vendorContracts, { vendorId: vendor.id }).subscribe(c => this.contracts.set(c));
    if (vendor.type === VendorType.Carrier) {
      this.api.get<VendorPerformance>(ApiService.path(ApiEndpoints.vendors, vendor.id, ApiActions.performance))
        .subscribe(p => this.performance.set(p));
    }
  }
}
