import { Component, Input } from '@angular/core';
import { toneOf } from '../core/models/enums';

/** Coloured badge for any status value; the colour comes from one tone table. */
@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `<span class="badge" [class]="'badge ' + tone">{{ label }}</span>`
})
export class StatusBadgeComponent {
  protected tone = '';
  protected label = '';

  @Input({ required: true }) set status(value: string) {
    this.tone = toneOf(value);
    this.label = value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }
}
