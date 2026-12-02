import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { QuotationStatus } from '../../core/models/enums';
import { QuotationDetails, QuotationLine, SubmitResult } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { DisplayFormats } from '../../shared/formatting';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

const IdParam = 'id';

@Component({
  selector: 'app-quotation-detail',
  standalone: true,
  imports: [DecimalPipe, DataTableComponent, StatusBadgeComponent, HasPermissionDirective],
  template: `
    @if (q(); as q) {
      <div class="page">
        <div class="page-header">
          <div><h1>{{ q.number }} <app-status-badge [status]="q.status" /></h1>
            <div class="subtitle">{{ q.customerName }} · request {{ q.shipmentRequestNumber }} · valid until {{ q.validUntil }}</div></div>
          @if (q.status === statuses.Draft) {
            <button class="btn btn-primary" *appCan="permissions.salesWrite" (click)="submit(q.id)">Submit for approval</button>
          }
        </div>
        @if (q.pendingApprovalRole) { <div class="card">Waiting for approval by <strong>{{ q.pendingApprovalRole }}</strong>.</div> }
        @if (q.rejectionReason) { <div class="card">Rejected: {{ q.rejectionReason }}</div> }
        <div class="card">
          <app-data-table [columns]="columns" [rows]="q.lines" />
          <table class="data"><tbody>
            <tr><td>Subtotal</td><td class="num">{{ q.subtotal | number: formats.money }} {{ q.currency }}</td></tr>
            <tr><td>Tax ({{ q.taxRate * 100 }} %)</td><td class="num">{{ q.taxAmount | number: formats.money }}</td></tr>
            <tr><td><strong>Total</strong></td><td class="num"><strong>{{ q.total | number: formats.money }} {{ q.currency }}</strong></td></tr>
          </tbody></table>
        </div>
      </div>
    }`
})
export class QuotationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly permissions = Permissions;
  protected readonly formats = DisplayFormats;
  protected readonly statuses = QuotationStatus;
  protected readonly q = signal<QuotationDetails | null>(null);
  protected readonly columns: Column<QuotationLine>[] = [
    { key: 'chargeType', header: 'Charge' }, { key: 'description', header: 'Description' },
    { key: 'quantity', header: 'Qty', kind: ColumnKind.number }, { key: 'unitPrice', header: 'Unit price', kind: ColumnKind.money },
    { key: 'lineTotal', header: 'Line total', kind: ColumnKind.money }
  ];

  ngOnInit(): void { this.load(); }

  protected submit(id: string): void {
    this.api.post<SubmitResult>(ApiService.path(ApiEndpoints.quotations, id, ApiActions.submit)).subscribe(result => {
      this.notifications.success(result.autoApproved ? 'Approved automatically.' : `Sent to ${result.requiredRole} for approval.`);
      this.load();
    });
  }

  private load(): void {
    const id = this.route.snapshot.paramMap.get(IdParam)!;
    this.api.get<QuotationDetails>(ApiService.path(ApiEndpoints.quotations, id)).subscribe(q => this.q.set(q));
  }
}
