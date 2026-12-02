import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { AuthService } from '../../core/auth/auth.service';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { ApprovalRequest } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

/** Approval inbox (requests routed to my role/department) and the company-wide approval overview. */
@Component({
  selector: 'app-approvals',
  standalone: true,
  imports: [FormsModule, DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Approvals</h1></div>
      @if (canDecide) {
        <div class="card">
          <h2>Waiting for me</h2>
          <app-data-table [columns]="columns" [rows]="pending()" [clickable]="true" (rowClick)="selected.set($event)" emptyText="Nothing to approve." />
          @if (selected(); as r) {
            <div class="form">
              <div class="field"><label>{{ r.documentType }} {{ r.documentNumber }} – comment</label><input [(ngModel)]="comment" /></div>
              <button class="btn btn-primary" (click)="decide(r, actions.approve)">Approve</button>
              <button class="btn btn-danger" [disabled]="!comment" (click)="decide(r, actions.reject)">Reject</button>
            </div>
          }
        </div>
      }
      <div class="card"><h2>All approval requests</h2><app-data-table [columns]="columns" [rows]="all()" /></div>
    </div>`
})
export class ApprovalsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly canDecide = inject(AuthService).can(Permissions.approvalsDecide);
  protected readonly actions = ApiActions;
  protected readonly pending = signal<ApprovalRequest[]>([]);
  protected readonly all = signal<ApprovalRequest[]>([]);
  protected readonly selected = signal<ApprovalRequest | null>(null);
  protected comment = '';
  protected readonly columns: Column<ApprovalRequest>[] = [
    { key: 'documentType', header: 'Document' }, { key: 'documentNumber', header: 'Number' },
    { key: 'amount', header: 'Amount', kind: ColumnKind.money }, { key: 'currency', header: '' },
    { key: 'requiredRole', header: 'Approver role' }, { key: 'status', header: 'Status', kind: ColumnKind.status },
    { key: 'requestedAtUtc', header: 'Requested', kind: ColumnKind.dateTime }
  ];

  ngOnInit(): void { this.load(); }

  protected decide(request: ApprovalRequest, action: string): void {
    this.api.post(ApiService.path(ApiEndpoints.approvals, request.id, action), { comment: this.comment || null }).subscribe(() => {
      this.notifications.success(`${request.documentNumber}: ${action}d.`);
      this.selected.set(null);
      this.comment = '';
      this.load();
    });
  }

  private load(): void {
    if (this.canDecide) {
      this.api.get<ApprovalRequest[]>(ApiService.path(ApiEndpoints.approvals, ApiActions.pending)).subscribe(p => this.pending.set(p));
    }
    this.api.get<ApprovalRequest[]>(ApiEndpoints.approvals).subscribe(a => this.all.set(a));
  }
}
