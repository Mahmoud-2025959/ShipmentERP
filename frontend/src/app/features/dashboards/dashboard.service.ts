import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiActions, ApiEndpoints, DashboardKind, ReportFormat } from '../../core/api-endpoints';
import { ApiService } from '../../core/http/api.service';
import { DashboardFilter, DashboardShipment } from '../../core/models/dashboards';
import { ShipmentMetric } from '../../core/models/enums';
import { PagedResult } from '../../core/models/models';
import { QueryValue } from '../../core/query';

const FileNameHeaderFallback = 'dashboard';
const FileExtensions: Record<ReportFormat, string> = { Excel: '.xlsx', Pdf: '.pdf' };

/** Dashboards, drill-down and export all send the same filter, so they always show the same records. */
@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly api = inject(ApiService);

  load<T>(kind: DashboardKind, filter: DashboardFilter): Observable<T> {
    return this.api.get<T>(ApiService.path(ApiEndpoints.dashboards, kind), this.query(filter));
  }

  drillDown(metric: ShipmentMetric, filter: DashboardFilter, page: number): Observable<PagedResult<DashboardShipment>> {
    return this.api.get(ApiService.path(ApiEndpoints.dashboards, ApiActions.shipments), { ...this.query(filter), metric, page });
  }

  export(kind: DashboardKind, format: ReportFormat, filter: DashboardFilter): void {
    this.api.download(ApiService.path(ApiEndpoints.dashboards, kind, ApiActions.export), { ...this.query(filter), format })
      .subscribe(blob => {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `${kind || FileNameHeaderFallback}-dashboard${FileExtensions[format]}`;
        anchor.click();
        URL.revokeObjectURL(url);
      });
  }

  private query(filter: DashboardFilter): Record<string, QueryValue> {
    return { ...filter };
  }
}
