import type { DailyUsage } from '@app/api/models';

export type Unit = 'day' | 'month';

export interface Bar {
  /** 2026-12-27 for a day, 2026-12 for a month. */
  period: string;
  usage: DailyUsage[];
}

export type Totals = Omit<DailyUsage, 'date' | 'model'>;

export function toIsoDate(date: Date): string {
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** One bar for every day or month between two dates, both included, even where nothing was used. */
export function toBars(usage: DailyUsage[], from: string, to: string, unit: Unit): Bar[] {
  const length = unit === 'day' ? 10 : 7;
  const byPeriod = Map.groupBy(usage, (day) => day.date.slice(0, length));

  const bars: Bar[] = [];
  const date = new Date(unit === 'day' ? from : from.slice(0, 7));
  for (;;) {
    const period = date.toISOString().slice(0, length);
    if (period > to) {
      return bars;
    }

    bars.push({ period, usage: byPeriod.get(period) ?? [] });
    if (unit === 'day') {
      date.setUTCDate(date.getUTCDate() + 1);
    } else {
      date.setUTCMonth(date.getUTCMonth() + 1);
    }
  }
}

export function sum(usage: DailyUsage[]): Totals {
  const totals: Totals = { requests: 0, promptTokens: 0, cachedTokens: 0, completionTokens: 0, reasoningTokens: 0, cost: 0 };
  for (const day of usage) {
    for (const key of Object.keys(totals) as (keyof Totals)[]) {
      totals[key] += day[key];
    }
  }

  return totals;
}

/** Totals per model, the most expensive first. */
export function byModel(usage: DailyUsage[]): (Totals & { model: string })[] {
  return [...Map.groupBy(usage, (day) => day.model)]
    .map(([model, days]) => ({ model, ...sum(days) }))
    .sort((a, b) => b.cost - a.cost || b.requests - a.requests);
}

/** The next round number, for the top of an axis. */
export function roundUp(value: number): number {
  const magnitude = 10 ** Math.floor(Math.log10(value));
  return [1, 1.5, 2, 3, 4, 5, 6, 8, 10].map((step) => step * magnitude).find((candidate) => candidate >= value) ?? value;
}
