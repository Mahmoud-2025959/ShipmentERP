import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiEndpoints } from '../../core/api-endpoints';
import { AppRoutes, link } from '../../core/app-routes';
import { ApiService } from '../../core/http/api.service';
import { ShipmentStatus } from '../../core/models/enums';
import { PagedResult, ShipmentListItem } from '../../core/models/models';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

@Component({
  selector: 'app-shipments',
  standalone: true,
  imports: [FormsModule, DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Shipments</h1>
        <div class="actions">
          <input placeholder="Number or customer" [(ngModel)]="search" (keyup.enter)="load(1)" />
          <select [(ngModel)]="status" (change)="load(1)"><option value="">All statuses</option>
            @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }</select>
          <label><input type="checkbox" [(ngModel)]="delayedOnly" (change)="load(1)" /> Delayed only</label>
        </div>
      </div>
      <div class="card">
        <app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="true" (rowClick)="open($event)"
                        [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" />
      </div>
    </div>`
})
export class ShipmentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  protected readonly statuses = Object.values(ShipmentStatus);
  protected readonly page = signal<PagedResult<ShipmentListItem> | null>(null);
  protected search = '';
  protected status = '';
  protected delayedOnly = false;
  protected readonly columns: Column<ShipmentListItem>[] = [
    { key: 'number', header: 'Shipment' }, { key: 'customerName', header: 'Customer' },
    { key: 'originCity', header: 'From' }, { key: 'destinationCity', header: 'To' },
    { key: 'status', header: 'Status', kind: ColumnKind.status }, { key: 'plannedDeliveryDate', header: 'Planned delivery', kind: ColumnKind.date },
    { key: 'carrierName', header: 'Carrier' }, { key: 'requiresExternalCarrier', header: 'External', kind: ColumnKind.flag }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<ShipmentListItem>>(ApiEndpoints.shipments,
      { search: this.search, status: this.status, delayedOnly: this.delayedOnly || null, page }).subscribe(p => this.page.set(p));
  }

  protected open(row: ShipmentListItem): void {
    this.router.navigateByUrl(link(AppRoutes.shipments, row.id));
  }
}
