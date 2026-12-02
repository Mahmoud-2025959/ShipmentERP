import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiEndpoints } from '../../core/api-endpoints';
import { ApiService } from '../../core/http/api.service';
import { AuditLog, PagedResult } from '../../core/models/models';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

/** Audit log: every business change with user, time and changed columns. */
@Component({
  selector: 'app-audit',
  standalone: true,
  imports: [FormsModule, DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Audit log</h1>
        <div class="actions"><input placeholder="Entity (e.g. Shipment)" [(ngModel)]="entityName" (keyup.enter)="load(1)" />
          <input placeholder="User" [(ngModel)]="userName" (keyup.enter)="load(1)" /><button class="btn" (click)="load(1)">Filter</button></div></div>
      <div class="card"><app-data-table [columns]="columns" [rows]="page()?.items ?? []"
            [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" /></div>
    </div>`
})
export class AuditComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly page = signal<PagedResult<AuditLog> | null>(null);
  protected entityName = '';
  protected userName = '';
  protected readonly columns: Column<AuditLog>[] = [
    { key: 'timestampUtc', header: 'When', kind: ColumnKind.dateTime }, { key: 'userName', header: 'User' },
    { key: 'action', header: 'Action', kind: ColumnKind.status }, { key: 'entityName', header: 'Entity' },
    { key: 'entityId', header: 'Id' }, { key: 'changedColumns', header: 'Changed' }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<AuditLog>>(ApiEndpoints.auditLogs, { entityName: this.entityName, userName: this.userName, page })
      .subscribe(p => this.page.set(p));
  }
}
