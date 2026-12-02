import { DatePipe, DecimalPipe, PercentPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Observable } from 'rxjs';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { ShipmentStatus, VendorType } from '../../core/models/enums';
import { Driver, Profitability, ShipmentDetails, Vendor, Warehouse } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { DisplayFormats } from '../../shared/formatting';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

const IdParam = 'id';
const MovingStatuses: ShipmentStatus[] = [ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery];

/**
 * One shipment: life-cycle actions offered only when the server's state machine allows them
 * (allowedNextStatuses), tracking history, assignments and profitability.
 */
@Component({
  selector: 'app-shipment-detail',
  standalone: true,
  imports: [FormsModule, DatePipe, DecimalPipe, PercentPipe, StatusBadgeComponent],
  template: `
    @if (s(); as s) {
      <div class="page">
        <div class="page-header">
          <div><h1>{{ s.number }} <app-status-badge [status]="s.status" />
            @if (s.isLate) { <span class="badge danger">Late</span> }</h1>
            <div class="subtitle">{{ s.customerName }} · order {{ s.salesOrderNumber }} · {{ s.origin.city }} → {{ s.destination.city }}
              · planned {{ s.plannedPickupDate }} → {{ s.plannedDeliveryDate }}</div></div>
        </div>

        @if (canWrite) {
          <div class="card">
            <h2>Next step</h2>
            <div class="form">
              @if (allows(statuses.AwaitingCarrier)) {
                <div class="field"><label>Reason for external carrier</label><input [(ngModel)]="reason" /></div>
                <button class="btn" (click)="run(requireCarrier(s.id))">Needs external carrier</button>
              }
              @if (allows(statuses.Scheduled)) {
                <div class="field"><label>Driver</label>
                  <select [(ngModel)]="driverId">@for (d of drivers(); track d.id) {
                    <option [value]="d.id">{{ d.name }}{{ d.carrierName ? ' (' + d.carrierName + ')' : '' }}</option> }</select></div>
                <div class="field"><label>Vehicle plate</label><input [(ngModel)]="plate" /></div>
                <button class="btn btn-primary" [disabled]="!driverId" (click)="run(assign(s.id))">Assign</button>
              }
              @if (allows(statuses.Dispatched)) {
                <div class="field"><label>Warehouse</label>
                  <select [(ngModel)]="warehouseId">@for (w of warehouses(); track w.id) { <option [value]="w.id">{{ w.code }} – {{ w.name }}</option> }</select></div>
                <button class="btn btn-primary" [disabled]="!warehouseId" (click)="run(dispatch(s.id))">Dispatch (cross-dock)</button>
              }
              @for (next of movingSteps(); track next) {
                <button class="btn btn-primary" (click)="run(move(s.id, next))">Mark {{ next }}</button>
              }
              @if (allows(statuses.Delayed)) {
                <div class="field"><label>Delay reason</label><input [(ngModel)]="reason" /></div>
                <button class="btn btn-danger" [disabled]="!reason" (click)="run(delay(s.id))">Report delay</button>
              }
              @if (allows(statuses.Delivered)) {
                <div class="field"><label>Received by</label><input [(ngModel)]="receivedBy" /></div>
                <button class="btn btn-primary" [disabled]="!receivedBy" (click)="run(deliver(s.id))">Confirm delivery</button>
              }
            </div>
          </div>
        }

        <div class="grid grid-2">
          <div class="card"><h2>Tracking history</h2>
            <ul class="timeline">@for (t of s.tracking; track $index) {
              <li><strong>{{ t.status }}</strong> · {{ t.occurredAtUtc | date: formats.dateTime }}
                @if (t.location) { · {{ t.location }} } @if (t.note) { <div class="muted">{{ t.note }}</div> }</li> }</ul></div>
          <div class="card"><h2>Assignments</h2>
            @for (a of s.assignments; track a.id) {
              <p>{{ a.driverName }} {{ a.carrierName ? '· ' + a.carrierName : '· own fleet' }} {{ a.vehiclePlate ?? '' }}
                <span class="muted">{{ a.assignedAtUtc | date: formats.dateTime }} {{ a.isActive ? '(active)' : '' }}</span></p>
            } @empty { <p class="muted">Not assigned yet.</p> }
            @if (s.delayReason) { <p><strong>Delay:</strong> {{ s.delayReason }}</p> }
            @if (s.receivedByName) { <p><strong>Received by:</strong> {{ s.receivedByName }}</p> }
          </div>
          @if (profit(); as p) {
            <div class="card"><h2>Profitability {{ p.isEstimate ? '(estimate)' : '' }}</h2>
              <table class="data"><tbody>
                <tr><td>Revenue {{ p.revenueIsInvoiced ? '(invoiced)' : '(order value)' }}</td><td class="num">{{ p.revenue | number: formats.money }}</td></tr>
                <tr><td>Carrier cost {{ p.carrierCostIsEstimated ? '(accrued)' : '' }}</td><td class="num">{{ p.carrierCost | number: formats.money }}</td></tr>
                <tr><td>Expenses</td><td class="num">{{ p.expenses | number: formats.money }}</td></tr>
                <tr><td><strong>Profit</strong></td><td class="num"><strong>{{ p.profit | number: formats.money }}</strong>
                  @if (p.margin !== null && p.margin !== undefined) { ({{ p.margin | percent: formats.percent }}) }</td></tr>
              </tbody></table></div>
          }
        </div>
      </div>
    }`
})
export class ShipmentDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly formats = DisplayFormats;
  protected readonly statuses = ShipmentStatus;
  protected readonly canWrite = this.auth.can(Permissions.shipmentsWrite);
  protected readonly s = signal<ShipmentDetails | null>(null);
  protected readonly profit = signal<Profitability | null>(null);
  protected readonly drivers = signal<Driver[]>([]);
  protected readonly warehouses = signal<Warehouse[]>([]);
  private readonly carriers = signal<Vendor[]>([]);
  protected readonly movingSteps = computed(() => (this.s()?.allowedNextStatuses ?? []).filter(st => MovingStatuses.includes(st)));
  protected driverId = '';
  protected warehouseId = '';
  protected plate = '';
  protected reason = '';
  protected receivedBy = '';
  private id = '';

  ngOnInit(): void {
    this.id = this.route.snapshot.paramMap.get(IdParam)!;
    this.load();
    if (this.canWrite) {
      this.api.get<Driver[]>(ApiEndpoints.drivers, { availableOnly: true }).subscribe(d => this.drivers.set(d));
      this.api.get<Vendor[]>(ApiEndpoints.vendors, { type: VendorType.Carrier }).subscribe(v => this.carriers.set(v));
    }
    if (this.auth.can(Permissions.warehouseRead)) {
      this.api.get<Warehouse[]>(ApiEndpoints.warehouses, { isActive: true }).subscribe(w => this.warehouses.set(w));
    }
  }

  protected allows(status: ShipmentStatus): boolean {
    return this.s()?.allowedNextStatuses.includes(status) ?? false;
  }

  protected run(action: Observable<unknown>): void {
    action.subscribe(() => {
      this.notifications.success('Shipment updated.');
      this.reason = '';
      this.load();
    });
  }

  protected requireCarrier(id: string) { return this.api.post(this.url(id, ApiActions.requireExternalCarrier), { reason: this.reason }); }

  /** External drivers are assigned together with their carrier (resolved from the carrier list by name). */
  protected assign(id: string) {
    const driver = this.drivers().find(d => d.id === this.driverId);
    const carrierVendorId = driver?.carrierName ? this.carriers().find(c => c.name === driver.carrierName)?.id ?? null : null;
    return this.api.post(this.url(id, ApiActions.assign), { carrierVendorId, driverId: this.driverId, vehiclePlate: this.plate || null });
  }

  protected dispatch(id: string) { return this.api.post(this.url(id, ApiActions.dispatch), { warehouseId: this.warehouseId }); }

  protected move(id: string, status: ShipmentStatus) { return this.api.post(this.url(id, ApiActions.status), { status }); }

  protected delay(id: string) { return this.api.post(this.url(id, ApiActions.delay), { reason: this.reason }); }

  protected deliver(id: string) { return this.api.post(this.url(id, ApiActions.deliver), { receivedByName: this.receivedBy }); }

  private url(id: string, action: string): string {
    return ApiService.path(ApiEndpoints.shipments, id, action);
  }

  private load(): void {
    this.api.get<ShipmentDetails>(ApiService.path(ApiEndpoints.shipments, this.id)).subscribe(s => this.s.set(s));
    if (this.auth.can(Permissions.financeRead)) {
      this.api.get<Profitability>(ApiService.path(ApiEndpoints.shipments, this.id, ApiActions.profitability)).subscribe(p => this.profit.set(p));
    }
  }
}
