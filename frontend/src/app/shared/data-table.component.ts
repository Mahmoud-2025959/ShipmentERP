import { DatePipe, DecimalPipe, PercentPipe } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { DisplayFormats } from './formatting';
import { StatusBadgeComponent } from './status-badge.component';

export const ColumnKind = {
  text: 'text', number: 'number', money: 'money', date: 'date', dateTime: 'dateTime', status: 'status', percent: 'percent', flag: 'flag'
} as const;
export type ColumnKind = (typeof ColumnKind)[keyof typeof ColumnKind];

export interface Column<T> { key: keyof T & string; header: string; kind?: ColumnKind; }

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
                    @case (kinds.money) { {{ numeric(row, c) | number: moneyFormat }} }
                    @case (kinds.number) { {{ numeric(row, c) | number: numberFormat }} }
                    @case (kinds.percent) { {{ numeric(row, c) | percent: percentFormat }} }
                    @case (kinds.date) { {{ temporal(row, c) | date: dateFormat }} }
                    @case (kinds.dateTime) { {{ temporal(row, c) | date: dateTimeFormat }} }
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
  protected readonly moneyFormat = DisplayFormats.money;
  protected readonly numberFormat = DisplayFormats.number;
  protected readonly percentFormat = DisplayFormats.percent;
  protected readonly dateFormat = DisplayFormats.date;
  protected readonly dateTimeFormat = DisplayFormats.dateTime;
  protected readonly yes = Yes;

  protected value(row: T, column: Column<T>): unknown {
    return row[column.key];
  }

  /** Narrows a cell to what DecimalPipe/PercentPipe accept; anything else renders empty. */
  protected numeric(row: T, column: Column<T>): number | string | null {
    const cell = this.value(row, column);
    return typeof cell === 'number' || typeof cell === 'string' ? cell : null;
  }

  /** Narrows a cell to what DatePipe accepts (ISO strings from the API, epoch numbers or Date objects). */
  protected temporal(row: T, column: Column<T>): Date | number | string | null {
    const cell = this.value(row, column);
    return cell instanceof Date || typeof cell === 'number' || typeof cell === 'string' ? cell : null;
  }

  protected asText(value: unknown): string {
    return String(value ?? '');
  }

  protected isNumeric(column: Column<T>): boolean {
    return column.kind === ColumnKind.money || column.kind === ColumnKind.number || column.kind === ColumnKind.percent;
  }
}
