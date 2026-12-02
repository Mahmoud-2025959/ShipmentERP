import { Component, Input, inject } from '@angular/core';
import { DashboardKind, ReportFormats } from '../../core/api-endpoints';
import { DashboardFilter } from '../../core/models/dashboards';
import { DashboardService } from './dashboard.service';

@Component({
  selector: 'app-export-buttons',
  standalone: true,
  template: `
    <div class="actions">
      <button class="btn" (click)="service.export(kind, formats.excel, filter)">Export Excel</button>
      <button class="btn" (click)="service.export(kind, formats.pdf, filter)">Export PDF</button>
    </div>`
})
export class ExportButtonsComponent {
  @Input({ required: true }) kind!: DashboardKind;
  @Input() filter: DashboardFilter = {};
  protected readonly service = inject(DashboardService);
  protected readonly formats = ReportFormats;
}
