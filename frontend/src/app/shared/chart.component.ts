import { AfterViewInit, Component, ElementRef, Input, OnChanges, OnDestroy, ViewChild } from '@angular/core';
import Chart, { ChartType } from 'chart.js/auto';

export interface ChartSeries { label: string; data: number[]; }

/** Palette used by every chart, so the same series keeps the same colour across dashboards. */
const Palette = ['#1d5fd1', '#1f9d61', '#d98b0b', '#d0383f', '#2b8ac6', '#7b4fd1', '#5c6f8a', '#c2577f'];
const ChartHeightPx = 260;

/** Thin wrapper around Chart.js: give it labels and series, it draws and redraws on change. */
@Component({
  selector: 'app-chart',
  standalone: true,
  template: `<div [style.height.px]="height"><canvas #canvas></canvas></div>`
})
export class ChartComponent implements AfterViewInit, OnChanges, OnDestroy {
  @Input({ required: true }) type: ChartType = 'bar';
  @Input({ required: true }) labels: string[] = [];
  @Input({ required: true }) series: ChartSeries[] = [];
  @Input() height = ChartHeightPx;
  @ViewChild('canvas') private canvas?: ElementRef<HTMLCanvasElement>;
  private chart?: Chart;

  ngAfterViewInit(): void { this.render(); }

  ngOnChanges(): void { this.render(); }

  ngOnDestroy(): void { this.chart?.destroy(); }

  private render(): void {
    if (!this.canvas) {
      return;
    }
    this.chart?.destroy();
    const circular = this.type === 'doughnut' || this.type === 'pie';
    this.chart = new Chart(this.canvas.nativeElement, {
      type: this.type,
      data: {
        labels: this.labels,
        datasets: this.series.map((s, i) => ({
          label: s.label,
          data: s.data,
          backgroundColor: circular ? Palette : Palette[i % Palette.length],
          borderColor: circular ? '#fff' : Palette[i % Palette.length]
        }))
      },
      options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: circular || this.series.length > 1 } } }
    });
  }
}
