import { Component, EventEmitter, OnInit, Output, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { switchMap } from 'rxjs';
import { ApiEndpoints } from '../../core/api-endpoints';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { ChargeType } from '../../core/models/enums';
import { CreatedResponse, CustomerListItem, PagedResult } from '../../core/models/models';
import { today } from '../../shared/formatting';

const Country = 'Egypt';
const Currency = 'EGP';
const TaxRate = 0.14;
const ValidityDays = 14;
const MaxCustomers = 100;
const DayMs = 86_400_000;

/** Steps 1–2 in one form: the customer's shipment request and its priced quotation (freight + handling). */
@Component({
  selector: 'app-new-quotation',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="card">
      <h2>New shipment request and quotation</h2>
      <div class="form">
        <div class="field"><label>Customer</label>
          <select [(ngModel)]="d.customerId">@for (c of customers(); track c.id) { <option [value]="c.id">{{ c.name }}</option> }</select></div>
        <div class="field"><label>From (city)</label><input [(ngModel)]="d.originCity" /></div>
        <div class="field"><label>To (city)</label><input [(ngModel)]="d.destinationCity" /></div>
        <div class="field"><label>Cargo</label><input [(ngModel)]="d.cargo" /></div>
        <div class="field"><label>Weight kg</label><input type="number" [(ngModel)]="d.weightKg" /></div>
        <div class="field"><label>Volume m³</label><input type="number" [(ngModel)]="d.volumeCbm" /></div>
        <div class="field"><label>Pieces</label><input type="number" [(ngModel)]="d.pieces" /></div>
        <div class="field"><label>Pick-up date</label><input type="date" [(ngModel)]="d.pickup" /></div>
        <div class="field"><label>Freight price</label><input type="number" [(ngModel)]="d.freight" /></div>
        <div class="field"><label>Handling price</label><input type="number" [(ngModel)]="d.handling" /></div>
        <button class="btn btn-primary" [disabled]="!d.customerId" (click)="create()">Create quotation</button>
      </div>
    </div>`
})
export class NewQuotationComponent implements OnInit {
  @Output() created = new EventEmitter<string>();
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly customers = signal<CustomerListItem[]>([]);
  protected d = { customerId: '', originCity: 'Cairo', destinationCity: 'Alexandria', cargo: 'Electronics', weightKg: 1200, volumeCbm: 8,
    pieces: 40, pickup: today(), freight: 10000, handling: 750 };

  ngOnInit(): void {
    this.api.get<PagedResult<CustomerListItem>>(ApiEndpoints.customers, { pageSize: MaxCustomers }).subscribe(p => this.customers.set(p.items));
  }

  protected create(): void {
    const d = this.d;
    const address = (city: string) => ({ line1: city, city, country: Country });
    const validUntil = new Date(Date.parse(d.pickup) + ValidityDays * DayMs).toISOString().slice(0, 10);
    this.api.post<CreatedResponse>(ApiEndpoints.shipmentRequests, {
      customerId: d.customerId, origin: address(d.originCity), destination: address(d.destinationCity),
      cargo: { description: d.cargo, weightKg: d.weightKg, volumeCbm: d.volumeCbm, pieces: d.pieces }, requestedPickupDate: d.pickup
    }).pipe(switchMap(request => this.api.post<CreatedResponse>(ApiEndpoints.quotations, {
      shipmentRequestId: request.id, currency: Currency, validUntil, taxRate: TaxRate,
      lines: [
        { chargeType: ChargeType.Freight, description: `Road freight ${d.originCity}-${d.destinationCity}`, quantity: 1, unitPrice: d.freight },
        { chargeType: ChargeType.Handling, description: 'Loading / unloading', quantity: 1, unitPrice: d.handling }
      ]
    }))).subscribe(quotation => {
      this.notifications.success(`Quotation ${quotation.number ?? ''} created.`);
      this.created.emit(quotation.id);
    });
  }
}
