import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { InventoryMovementType } from '../../core/models/enums';
import { CustomerListItem, InventoryItem, InventoryMovement, PagedResult, Warehouse, WarehouseAvailability } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

const MaxCustomers = 100;

/** Warehouse & Inventory: utilisation, stock per customer, incoming goods, damage/loss reports and the movement history. */
@Component({
  selector: 'app-warehouses',
  standalone: true,
  imports: [FormsModule, DataTableComponent, HasPermissionDirective],
  template: `
    <div class="page">
      <div class="page-header"><h1>Warehouses</h1></div>
      <div class="card"><app-data-table [columns]="warehouseColumns" [rows]="warehouses()" [clickable]="true" (rowClick)="select($event)" /></div>
      @if (selected(); as w) {
        <div class="card" *appCan="permissions.warehouseWrite">
          <h2>Receive goods into {{ w.code }}</h2>
          <div class="form">
            <div class="field"><label>Customer</label>
              <select [(ngModel)]="receipt.customerId">@for (c of customers(); track c.id) { <option [value]="c.id">{{ c.name }}</option> }</select></div>
            <div class="field"><label>SKU</label><input [(ngModel)]="receipt.sku" /></div>
            <div class="field"><label>Description</label><input [(ngModel)]="receipt.description" /></div>
            <div class="field"><label>m³ per unit</label><input type="number" [(ngModel)]="receipt.volumePerUnitCbm" /></div>
            <div class="field"><label>Quantity</label><input type="number" [(ngModel)]="receipt.quantity" /></div>
            <button class="btn btn-primary" (click)="receive(w)">Receive</button>
          </div>
        </div>
        <div class="grid grid-2">
          <div class="card"><h2>Stock in {{ w.code }}</h2>
            <app-data-table [columns]="itemColumns" [rows]="items()" [clickable]="true" (rowClick)="showMovements($event)" emptyText="No stock." />
            @if (item(); as i) {
              <div class="form" *appCan="permissions.warehouseWrite">
                <div class="field"><label>Report loss of {{ i.sku }}</label>
                  <select [(ngModel)]="loss.type"><option [value]="lossTypes.Damaged">Damaged</option><option [value]="lossTypes.Missing">Missing</option></select></div>
                <div class="field"><label>Quantity</label><input type="number" [(ngModel)]="loss.quantity" /></div>
                <div class="field"><label>Reason</label><input [(ngModel)]="loss.reason" /></div>
                <button class="btn btn-danger" [disabled]="!loss.reason" (click)="reportLoss(i)">Write off</button>
              </div>
            }
          </div>
          <div class="card"><h2>Movements {{ item()?.sku ?? '' }}</h2>
            <app-data-table [columns]="movementColumns" [rows]="movements()" emptyText="Select a stock line." /></div>
        </div>
      }
    </div>`
})
export class WarehousesComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly permissions = Permissions;
  protected readonly lossTypes = InventoryMovementType;
  protected readonly warehouses = signal<Warehouse[]>([]);
  protected readonly selected = signal<Warehouse | null>(null);
  protected readonly items = signal<InventoryItem[]>([]);
  protected readonly item = signal<InventoryItem | null>(null);
  protected readonly movements = signal<InventoryMovement[]>([]);
  protected readonly customers = signal<CustomerListItem[]>([]);
  protected receipt = { customerId: '', sku: '', description: '', volumePerUnitCbm: 0.1, quantity: 1 };
  protected loss = { type: InventoryMovementType.Damaged as string, quantity: 1, reason: '' };

  protected readonly warehouseColumns: Column<Warehouse>[] = [
    { key: 'code', header: 'Code' }, { key: 'name', header: 'Name' }, { key: 'capacityCbm', header: 'Capacity m³', kind: ColumnKind.number },
    { key: 'usedCbm', header: 'Used m³', kind: ColumnKind.number }, { key: 'freeCbm', header: 'Free m³', kind: ColumnKind.number },
    { key: 'utilization', header: 'Utilisation', kind: ColumnKind.percent }, { key: 'itemCount', header: 'Stock lines', kind: ColumnKind.number },
    { key: 'isActive', header: 'Active', kind: ColumnKind.flag }
  ];
  protected readonly itemColumns: Column<InventoryItem>[] = [
    { key: 'customerName', header: 'Customer' }, { key: 'sku', header: 'SKU' }, { key: 'description', header: 'Description' },
    { key: 'quantityOnHand', header: 'On hand', kind: ColumnKind.number }, { key: 'volumeOnHandCbm', header: 'm³', kind: ColumnKind.number }
  ];
  protected readonly movementColumns: Column<InventoryMovement>[] = [
    { key: 'occurredAtUtc', header: 'When', kind: ColumnKind.dateTime }, { key: 'type', header: 'Type', kind: ColumnKind.status },
    { key: 'quantityChange', header: 'Change', kind: ColumnKind.number }, { key: 'shipmentNumber', header: 'Shipment' },
    { key: 'reference', header: 'Reference' }, { key: 'reason', header: 'Reason' }
  ];

  ngOnInit(): void {
    this.loadWarehouses();
    this.api.get<PagedResult<CustomerListItem>>(ApiEndpoints.customers, { pageSize: MaxCustomers }).subscribe({
      next: p => this.customers.set(p.items), error: () => this.customers.set([])
    });
  }

  protected select(warehouse: Warehouse): void {
    this.selected.set(warehouse);
    this.item.set(null);
    this.movements.set([]);
    this.api.get<WarehouseAvailability>(ApiService.path(ApiEndpoints.warehouses, warehouse.id, ApiActions.availability))
      .subscribe(a => this.items.set(a.items));
  }

  protected showMovements(item: InventoryItem): void {
    this.item.set(item);
    this.api.get<PagedResult<InventoryMovement>>(ApiEndpoints.inventoryMovements, { inventoryItemId: item.id })
      .subscribe(p => this.movements.set(p.items));
  }

  protected receive(warehouse: Warehouse): void {
    this.api.post(ApiService.path(ApiEndpoints.warehouses, warehouse.id, ApiActions.receipts), this.receipt).subscribe(() => {
      this.notifications.success('Goods received.');
      this.refresh(warehouse);
    });
  }

  protected reportLoss(item: InventoryItem): void {
    this.api.post(ApiService.path(ApiEndpoints.inventoryItems, item.id, ApiActions.losses), this.loss).subscribe(() => {
      this.notifications.success('Loss recorded.');
      this.loss.reason = '';
      this.refresh(this.selected()!);
    });
  }

  private refresh(warehouse: Warehouse): void {
    this.loadWarehouses();
    this.select(warehouse);
  }

  private loadWarehouses(): void {
    this.api.get<Warehouse[]>(ApiEndpoints.warehouses).subscribe(w => this.warehouses.set(w));
  }
}
