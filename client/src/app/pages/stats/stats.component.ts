import { PercentPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { DailyUsage } from '@app/api/models';
import { UsageApi } from '@app/api/usage.api';
import { ModelSelection } from '@app/state/model-selection';
import { CompactNumberPipe, formatCompact } from '@app/ui/compact-number.pipe';
import { CostPipe, formatCost } from '@app/ui/cost.pipe';
import { byModel, roundUp, sum, toBars, toIsoDate, type Totals, type Unit } from './usage';

interface Range {
  label: string;
  unit: Unit;
  /** Null for everything there is. */
  start: ((today: Date) => Date) | null;
}

const RANGES: Range[] = [
  { label: 'Today', unit: 'day', start: (today) => today },
  { label: 'Last 7 days', unit: 'day', start: (today) => new Date(today.getFullYear(), today.getMonth(), today.getDate() - 6) },
  { label: 'Last 30 days', unit: 'day', start: (today) => new Date(today.getFullYear(), today.getMonth(), today.getDate() - 29) },
  { label: 'Last 12 months', unit: 'month', start: (today) => new Date(today.getFullYear(), today.getMonth() - 11, 1) },
  { label: 'All time', unit: 'month', start: null },
];

const METRICS = [
  { label: 'Cost', format: formatCost, of: (totals: Totals) => totals.cost },
  { label: 'Tokens', format: formatCompact, of: (totals: Totals) => totals.promptTokens + totals.completionTokens },
  { label: 'Requests', format: formatCompact, of: (totals: Totals) => totals.requests },
];

// What fits next to each other on a phone.
const MAX_AXIS_LABELS = 5;

@Component({
  selector: 'app-stats',
  imports: [CompactNumberPipe, CostPipe, FormsModule, PercentPipe],
  templateUrl: './stats.component.html',
})
export class StatsComponent {
  private readonly api = inject(UsageApi);
  protected readonly modelSelection = inject(ModelSelection);

  protected readonly ranges = RANGES;
  protected readonly metrics = METRICS;
  protected readonly range = signal(RANGES[2]);
  protected readonly metric = signal(METRICS[0]);

  /** Null until loaded. */
  protected readonly usage = signal<DailyUsage[] | null>(null);
  protected readonly totals = computed(() => sum(this.usage() ?? []));
  protected readonly models = computed(() => byModel(this.usage() ?? []));

  /** The bar being pointed at. */
  protected readonly activePeriod = signal<string | null>(null);

  protected readonly chart = computed(() => {
    const usage = this.usage() ?? [];
    const { unit, start } = this.range();
    const { of, format } = this.metric();
    const today = new Date();
    const from = start ? toIsoDate(start(today)) : usage.reduce((first, day) => (day.date < first ? day.date : first), toIsoDate(today));

    const bars = toBars(usage, from, toIsoDate(today), unit).map((bar) => ({
      period: bar.period,
      value: of(sum(bar.usage)),
      models: byModel(bar.usage)
        .sort((a, b) => of(b) - of(a))
        .map((model) => ({ name: model.model, text: format(of(model)) })),
    }));
    const labelEvery = Math.ceil(bars.length / MAX_AXIS_LABELS);
    const top = roundUp(Math.max(...bars.map((bar) => bar.value)) || 1);
    return {
      top: format(top),
      bars: bars.map((bar, index) => ({
        ...bar,
        text: format(bar.value),
        percent: (bar.value / top) * 100,
        // Counted from the end, so that today always has one.
        label: (bars.length - 1 - index) % labelEvery === 0 ? (unit === 'day' ? bar.period.slice(5) : bar.period) : '',
      })),
    };
  });

  /** A single bar would only repeat the totals. */
  protected readonly hasChart = computed(() => this.chart().bars.length > 1);

  protected readonly activeBar = computed(() => this.chart().bars.find((bar) => bar.period === this.activePeriod()));

  constructor() {
    void this.modelSelection.load();
    effect((onCleanup) => {
      const { start } = this.range();
      let isOutdated = false;
      onCleanup(() => (isOutdated = true));
      void this.api.list(start && toIsoDate(start(new Date()))).then((usage) => {
        if (!isOutdated) {
          this.usage.set(usage);
        }
      });
    });
  }
}
