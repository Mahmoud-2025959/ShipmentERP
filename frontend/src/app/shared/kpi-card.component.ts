import { Component, EventEmitter, Input, Output } from '@angular/core';
import { Tone } from '../core/models/enums';

/** A dashboard figure; clickable figures open their drill-down. */
@Component({
  selector: 'app-kpi-card',
  standalone: true,
  styles: [`
    .kpi { cursor: default; display: flex; flex-direction: column; gap: 6px; }
    .kpi.link { cursor: pointer; }
    .kpi.link:hover { border-color: var(--color-primary); }
    .label { color: var(--color-muted); font-size: 12px; font-weight: 600; text-transform: uppercase; letter-spacing: .04em; }
    .value { font-size: 26px; font-weight: 700; font-variant-numeric: tabular-nums; }
    .value.danger { color: var(--color-danger); } .value.success { color: var(--color-success); } .value.warning { color: var(--color-warning); }
    .hint { color: var(--color-muted); font-size: 12px; }`],
  template: `
    <div class="card kpi" [class.link]="drillable" (click)="drillable && open.emit()">
      <span class="label">{{ label }}</span>
      <span class="value" [class]="'value ' + tone">{{ value }}</span>
      @if (hint) { <span class="hint">{{ hint }}</span> }
    </div>`
})
export class KpiCardComponent {
  @Input({ required: true }) label = '';
  @Input({ required: true }) value: string | number | null = '';
  @Input() hint = '';
  @Input() tone: Tone = Tone.neutral;
  @Input() drillable = false;
  @Output() open = new EventEmitter<void>();
}
