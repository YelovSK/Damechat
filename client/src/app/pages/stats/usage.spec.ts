import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { DailyUsage } from '@app/api/models';
import { byModel, roundUp, toBars } from './usage.ts';

const use = (date: string, model: string, cost: number): DailyUsage => ({
  date,
  model,
  cost,
  requests: 1,
  promptTokens: 10,
  cachedTokens: 5,
  completionTokens: 2,
  reasoningTokens: 1,
});

test('has a bar for every day, also across months', () => {
  const bars = toBars([use('2026-03-01', 'a', 1), use('2026-03-01', 'b', 2)], '2026-02-27', '2026-03-02', 'day');
  assert.deepEqual(
    bars.map((bar) => [bar.period, bar.usage.length]),
    [
      ['2026-02-27', 0],
      ['2026-02-28', 0],
      ['2026-03-01', 2],
      ['2026-03-02', 0],
    ],
  );
});

test('groups by month up to and including the current one', () => {
  const bars = toBars([use('2025-12-31', 'a', 1), use('2026-02-01', 'a', 1)], '2025-12-31', '2026-02-01', 'month');
  assert.deepEqual(
    bars.map((bar) => [bar.period, bar.usage.length]),
    [
      ['2025-12', 1],
      ['2026-01', 0],
      ['2026-02', 1],
    ],
  );
});

test('adds up models, the most expensive first', () => {
  const models = byModel([use('2026-01-01', 'a', 1), use('2026-01-01', 'b', 5), use('2026-01-02', 'a', 1)]);
  assert.deepEqual(
    models.map((model) => [model.model, model.cost, model.requests]),
    [
      ['b', 5, 1],
      ['a', 2, 2],
    ],
  );
});

test('rounds the axis up', () => {
  assert.deepEqual([3.2, 10, 0.5, 7300].map(roundUp), [4, 10, 0.5, 8000]);
});
