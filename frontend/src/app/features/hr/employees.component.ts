import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiEndpoints } from '../../core/api-endpoints';
import { ApiService } from '../../core/http/api.service';
import { Employee } from '../../core/models/models';
import { Column, ColumnKind, DataTableComponent } from '../../shared/data-table.component';

interface Department { id: string; code: string; name: string; isActive: boolean; employeeCount: number; }

/** HR: employee records and departments (master data used by Operations and Security). */
@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [DataTableComponent],
  template: `
    <div class="page">
      <div class="page-header"><h1>Employees</h1></div>
      <div class="grid grid-2">
        <div class="card"><h2>Departments</h2><app-data-table [columns]="departmentColumns" [rows]="departments()" /></div>
        <div class="card"><h2>Employees</h2><app-data-table [columns]="columns" [rows]="employees()" /></div>
      </div>
    </div>`
})
export class EmployeesComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly employees = signal<Employee[]>([]);
  protected readonly departments = signal<Department[]>([]);
  protected readonly columns: Column<Employee>[] = [
    { key: 'employeeNumber', header: 'No.' }, { key: 'fullName', header: 'Name' }, { key: 'department', header: 'Department' },
    { key: 'jobTitle', header: 'Position' }, { key: 'status', header: 'Status', kind: ColumnKind.status }
  ];
  protected readonly departmentColumns: Column<Department>[] = [
    { key: 'code', header: 'Code' }, { key: 'name', header: 'Name' },
    { key: 'employeeCount', header: 'Employees', kind: ColumnKind.number }, { key: 'isActive', header: 'Active', kind: ColumnKind.flag }
  ];

  ngOnInit(): void {
    this.api.get<Employee[]>(ApiEndpoints.employees).subscribe(e => this.employees.set(e));
    this.api.get<Department[]>(ApiEndpoints.departments).subscribe(d => this.departments.set(d));
  }
}
