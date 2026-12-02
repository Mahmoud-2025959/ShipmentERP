import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiActions, ApiEndpoints } from '../../core/api-endpoints';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { ApiService } from '../../core/http/api.service';
import { NotificationService } from '../../core/http/notification.service';
import { AttendanceOverview, Employee, EmployeeAttendance } from '../../core/models/models';
import { Permissions } from '../../core/permissions';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

/** HR attendance: check-in/out (late arrivals detected by the server's shift rule) and the overview per employee. */
@Component({
  selector: 'app-attendance',
  standalone: true,
  imports: [FormsModule, DataTableComponent, HasPermissionDirective],
  template: `
    <div class="page">
      <div class="page-header"><h1>Attendance</h1></div>
      <div class="card" *appCan="permissions.hrWrite">
        <div class="form">
          <div class="field"><label>Employee</label>
            <select [(ngModel)]="employeeId">@for (e of employees(); track e.id) { <option [value]="e.id">{{ e.fullName }}</option> }</select></div>
          <button class="btn btn-primary" [disabled]="!employeeId" (click)="clock(actions.checkIn)">Check in</button>
          <button class="btn" [disabled]="!employeeId" (click)="clock(actions.checkOut)">Check out</button>
        </div>
      </div>
      <div class="card">
        <div class="form">
          <div class="field"><label>From</label><input type="date" [(ngModel)]="from" /></div>
          <div class="field"><label>To</label><input type="date" [(ngModel)]="to" /></div>
          <button class="btn" (click)="load()">Show</button>
        </div>
        @if (overview(); as o) { <p class="muted">{{ o.from }} → {{ o.to }}</p> }
        <app-data-table [columns]="columns" [rows]="overview()?.employees ?? []" />
      </div>
    </div>`
})
export class AttendanceComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly permissions = Permissions;
  protected readonly actions = ApiActions;
  protected readonly employees = signal<Employee[]>([]);
  protected readonly overview = signal<AttendanceOverview | null>(null);
  protected employeeId = '';
  protected from = '';
  protected to = '';
  protected readonly columns: Column<EmployeeAttendance>[] = [
    { key: 'employeeName', header: 'Employee' }, { key: 'departmentName', header: 'Department' },
    { key: 'present', header: 'Present', kind: ColumnKind.number }, { key: 'late', header: 'Late', kind: ColumnKind.number },
    { key: 'absent', header: 'Absent', kind: ColumnKind.number }, { key: 'onLeave', header: 'On leave', kind: ColumnKind.number },
    { key: 'workedHours', header: 'Hours', kind: ColumnKind.number }, { key: 'attendanceRate', header: 'Attendance', kind: ColumnKind.percent }
  ];

  ngOnInit(): void {
    this.api.get<Employee[]>(ApiEndpoints.employees).subscribe(e => this.employees.set(e));
    this.load();
  }

  protected load(): void {
    this.api.get<AttendanceOverview>(ApiService.path(ApiEndpoints.attendance, ApiActions.overview), { from: this.from, to: this.to })
      .subscribe(o => this.overview.set(o));
  }

  protected clock(action: string): void {
    this.api.post(ApiService.path(ApiEndpoints.attendance, action), { employeeId: this.employeeId }).subscribe(() => {
      this.notifications.success('Recorded.');
      this.load();
    });
  }
}
