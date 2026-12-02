import { Injectable, signal } from '@angular/core';
import { Tone } from '../models/enums';

export interface Toast { id: number; text: string; tone: Tone; }

const ToastLifetimeMs = 5000;

/** Short messages shown in the corner (success after a command, problem details after an error). */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private nextId = 0;
  readonly toasts = signal<Toast[]>([]);

  success(text: string): void { this.push(text, Tone.success); }

  error(text: string): void { this.push(text, Tone.danger); }

  dismiss(id: number): void {
    this.toasts.update(list => list.filter(t => t.id !== id));
  }

  private push(text: string, tone: Tone): void {
    const toast = { id: ++this.nextId, text, tone };
    this.toasts.update(list => [...list, toast]);
    setTimeout(() => this.dismiss(toast.id), ToastLifetimeMs);
  }
}
