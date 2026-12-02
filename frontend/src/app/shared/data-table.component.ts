import { DatePipe, DecimalPipe, PercentPipe } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { StatusBadgeComponent } from './status-badge.component';

export const ColumnKind = {
  text: 'text', number: 'number', money: 'money', date: 'date', dateTime: 'dateTime', status: 'status', percent: 'percent', flag: 'flag'
} as const;
export type ColumnKind = (typeof ColumnKind)[keyof typeof ColumnKind];

export interface Column<T> { key: keyof T & string; header: string; kind?: ColumnKind; }

const DateFormat = 'yyyy-MM-dd';
const DateTimeFormat = 'yyyy-MM-dd HH:mm';
const MoneyFormat = '1.2-2';
const NumberFormat = '1.0-2';
const PercentFormat = '1.0-1';
const Yes = '✓';

/** Generic, typed table: columns declare how each value is formatted; rows can be clicked to drill down. */
@Component({
  selector: 'app-data-table',
  standalone: true,
  imports: [DatePipe, DecimalPipe, PercentPipe, StatusBadgeComponent],
  template: `
    @if (rows.length === 0) {
      <div class="empty">{{ emptyText }}</div>
    } @else {
      <table class="data">
        <thead><tr>@for (c of columns; track c.key) { <th [class.num]="isNumeric(c)">{{ c.header }}</th> }</tr></thead>
        <tbody>
          @for (row of rows; track $index) {
            <tr [class.clickable]="clickable" (click)="rowClick.emit(row)">
              @for (c of columns; track c.key) {
                <td [class.num]="isNumeric(c)">
                  @switch (c.kind) {
                    @case (kinds.money) { {{ value(row, c) | number: moneyFormat }} }
                    @case (kinds.number) { {{ value(row, c) | number: numberFormat }} }
                    @case (kinds.percent) { {{ value(row, c) | percent: percentFormat }} }
                    @case (kinds.date) { {{ value(row, c) | date: dateFormat }} }
                    @case (kinds.dateTime) { {{ value(row, c) | date: dateTimeFormat }} }
                    @case (kinds.status) { <app-status-badge [status]="asText(value(row, c))" /> }
                    @case (kinds.flag) { {{ value(row, c) ? yes : '' }} }
                    @default { {{ value(row, c) }} }
                  }
                </td>
              }
            </tr>
          }
        </tbody>
      </table>
      @if (totalPages > 1) {
        <div class="pager">
          <button class="btn btn-sm" [disabled]="page <= 1" (click)="pageChange.emit(page - 1)">‹</button>
          <span class="muted">{{ page }} / {{ totalPages }}</span>
          <button class="btn btn-sm" [disabled]="page >= totalPages" (click)="pageChange.emit(page + 1)">›</button>
        </div>
      }
    }`
})
export class DataTableComponent<T extends object> {
  @Input({ required: true }) columns: Column<T>[] = [];
  @Input({ required: true }) rows: T[] = [];
  @Input() clickable = false;
  @Input() page = 1;
  @Input() totalPages = 1;
  @Input() emptyText = 'No records.';
  @Output() rowClick = new EventEmitter<T>();
  @Output() pageChange = new EventEmitter<number>();

  protected readonly kinds = ColumnKind;
  protected readonly moneyFormat = MoneyFormat;
  protected readonly numberFormat = NumberFormat;
  protected readonly percentFormat = PercentFormat;
  protected readonly dateFormat = DateFormat;
  protected readonly dateTimeFormat = DateTimeFormat;
  protected readonly yes = Yes;

  protected value(row: T, column: Column<T>): unknown {
    return row[column.key];
  }

  protected asText(value: unknown): string {
    return String(value ?? '');
  }

  protected isNumeric(column: Column<T>): boolean {
    return column.kind === ColumnKind.money || column.kind === ColumnKind.number || column.kind === ColumnKind.percent;
  }
}
