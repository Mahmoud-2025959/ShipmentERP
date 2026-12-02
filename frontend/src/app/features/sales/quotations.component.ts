import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiEndpoints } from '../../core/api-endpoints';
import { AppRoutes, link } from '../../core/app-routes';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { QuotationStatus } from '../../core/models/enums';
import { PagedResult, QuotationListItem } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';
import { NewQuotationComponent } from './new-quotation.component';

@Component({
  selector: 'app-quotations',
  standalone: true,
  imports: [FormsModule, DataTableComponent, NewQuotationComponent, HasPermissionDirective],
  template: `
    <div class="page">
      <div class="page-header"><h1>Quotations</h1>
        <select [(ngModel)]="status" (change)="load(1)"><option value="">All statuses</option>
          @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }</select></div>
      <app-new-quotation *appCan="permissions.salesWrite" (created)="open($event)" />
      <div class="card">
        <app-data-table [columns]="columns" [rows]="page()?.items ?? []" [clickable]="true" (rowClick)="open($event.id)"
                        [page]="page()?.page ?? 1" [totalPages]="page()?.totalPages ?? 1" (pageChange)="load($event)" />
      </div>
    </div>`
})
export class QuotationsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  protected readonly permissions = Permissions;
  protected readonly statuses = Object.values(QuotationStatus);
  protected readonly page = signal<PagedResult<QuotationListItem> | null>(null);
  protected status = '';
  protected readonly columns: Column<QuotationListItem>[] = [
    { key: 'number', header: 'Quotation' }, { key: 'customerName', header: 'Customer' },
    { key: 'shipmentRequestNumber', header: 'Request' }, { key: 'total', header: 'Total', kind: ColumnKind.money },
    { key: 'currency', header: '' }, { key: 'status', header: 'Status', kind: ColumnKind.status },
    { key: 'validUntil', header: 'Valid until', kind: ColumnKind.date }
  ];

  ngOnInit(): void { this.load(1); }

  protected load(page: number): void {
    this.api.get<PagedResult<QuotationListItem>>(ApiEndpoints.quotations, { status: this.status, page }).subscribe(p => this.page.set(p));
  }

  protected open(id: string): void {
    this.router.navigateByUrl(link(AppRoutes.sales, AppRoutes.quotations, id));
  }
}
