import { Component, EventEmitter, OnInit, Output, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiEndpoints } from '../core/api-endpoints';
import { AuthService } from '../core/auth/auth.service';
import { ApiService } from '../core/http/api.service';
import { DashboardFilter } from '../core/models/dashboards';
import { ShipmentStatus, VendorType } from '../core/models/enums';
import { CustomerListItem, PagedResult, Vendor } from '../core/models/models';
import { Permissions } from '../core/permissions';

interface Option { id: string; name: string; }

const MaxOptions = 100;

/** The six BI filters (date range, department, customer, vendor, status, destination) shared by all dashboards. */
@Component({
  selector: 'app-filter-bar',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="card form">
      <div class="field"><label>From</label><input type="date" [(ngModel)]="filter.from" /></div>
      <div class="field"><label>To</label><input type="date" [(ngModel)]="filter.to" /></div>
      <div class="field"><label>Department</label>
        <select [(ngModel)]="filter.departmentId"><option value="">All</option>
          @for (d of departments(); track d.id) { <option [value]="d.id">{{ d.name }}</option> }</select></div>
      <div class="field"><label>Customer</label>
        <select [(ngModel)]="filter.customerId"><option value="">All</option>
          @for (c of customers(); track c.id) { <option [value]="c.id">{{ c.name }}</option> }</select></div>
      <div class="field"><label>Carrier</label>
        <select [(ngModel)]="filter.vendorId"><option value="">All</option>
          @for (v of carriers(); track v.id) { <option [value]="v.id">{{ v.name }}</option> }</select></div>
      <div class="field"><label>Shipment status</label>
        <select [(ngModel)]="filter.status"><option value="">All</option>
          @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }</select></div>
      <div class="field"><label>Destination city</label><input [(ngModel)]="filter.destination" placeholder="e.g. Alexandria" /></div>
      <div class="actions">
        <button class="btn btn-primary" (click)="apply()">Apply</button>
        <button class="btn" (click)="reset()">Reset</button>
      </div>
    </div>`
})
export class FilterBarComponent implements OnInit {
  @Output() filterChange = new EventEmitter<DashboardFilter>();

  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  protected filter: DashboardFilter = {};
  protected readonly statuses = Object.values(ShipmentStatus);
  protected readonly departments = signal<Option[]>([]);
  protected readonly customers = signal<Option[]>([]);
  protected readonly carriers = signal<Option[]>([]);

  ngOnInit(): void {
    this.api.get<Option[]>(ApiEndpoints.departments).subscribe(list => this.departments.set(list));
    if (this.auth.can(Permissions.customersRead)) {
      this.api.get<PagedResult<CustomerListItem>>(ApiEndpoints.customers, { pageSize: MaxOptions })
        .subscribe(page => this.customers.set(page.items));
    }
    if (this.auth.can(Permissions.vendorsRead)) {
      this.api.get<Vendor[]>(ApiEndpoints.vendors, { type: VendorType.Carrier }).subscribe(list => this.carriers.set(list));
    }
  }

  protected apply(): void {
    this.filterChange.emit({ ...this.filter });
  }

  protected reset(): void {
    this.filter = {};
    this.apply();
  }
}
