import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiEndpoints } from '../../core/api-endpoints';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { ApprovableDocumentType } from '../../core/models/enums';
import { ApprovalPolicy } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

/** Approval rules are data: which role approves which document type in which amount range. */
@Component({
  selector: 'app-approval-policies',
  standalone: true,
  imports: [FormsModule, DataTableComponent, HasPermissionDirective],
  template: `
    <div class="page">
      <div class="page-header"><h1>Approval policies</h1></div>
      <div class="card" *appCan="permissions.approvalPoliciesManage">
        <h2>New policy</h2>
        <div class="form">
          <div class="field"><label>Name</label><input [(ngModel)]="draft.name" /></div>
          <div class="field"><label>Document type</label>
            <select [(ngModel)]="draft.documentType">@for (t of types; track t) { <option [value]="t">{{ t }}</option> }</select></div>
          <div class="field"><label>Min amount</label><input type="number" [(ngModel)]="draft.minAmount" /></div>
          <div class="field"><label>Max amount (empty = no limit)</label><input type="number" [(ngModel)]="draft.maxAmount" /></div>
          <div class="field"><label>Approver role</label><input [(ngModel)]="draft.requiredRole" /></div>
          <button class="btn btn-primary" (click)="create()">Add policy</button>
        </div>
      </div>
      <div class="card"><app-data-table [columns]="columns" [rows]="policies()" /></div>
    </div>`
})
export class ApprovalPoliciesComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly permissions = Permissions;
  protected readonly types = Object.values(ApprovableDocumentType);
  protected readonly policies = signal<ApprovalPolicy[]>([]);
  protected draft = this.emptyDraft();
  protected readonly columns: Column<ApprovalPolicy>[] = [
    { key: 'name', header: 'Policy' }, { key: 'documentType', header: 'Document' },
    { key: 'minAmount', header: 'From', kind: ColumnKind.money }, { key: 'maxAmount', header: 'Below', kind: ColumnKind.money },
    { key: 'requiredRole', header: 'Approver role' }, { key: 'approverDepartmentName', header: 'Department' },
    { key: 'isActive', header: 'Active', kind: ColumnKind.flag }
  ];

  ngOnInit(): void { this.load(); }

  protected create(): void {
    const body = { ...this.draft, maxAmount: this.draft.maxAmount || null };
    this.api.post(ApiEndpoints.approvalPolicies, body).subscribe(() => {
      this.notifications.success('Policy added.');
      this.draft = this.emptyDraft();
      this.load();
    });
  }

  private load(): void {
    this.api.get<ApprovalPolicy[]>(ApiEndpoints.approvalPolicies).subscribe(p => this.policies.set(p));
  }

  private emptyDraft() {
    return { name: '', documentType: ApprovableDocumentType.Quotation as string, minAmount: 0, maxAmount: null as number | null, requiredRole: '' };
  }
}
