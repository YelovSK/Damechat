import assert from 'node:assert/strict';
import { test } from 'node:test';
import { matches } from './matches.ts';

test('finds words in any order and any text', () => {
  assert.ok(matches(' coin MIRA', ['Mira', null, 'The coin']));
  assert.ok(matches('', ['Mira']));
  assert.ok(!matches('mira rooftop', ['Mira', 'The coin']));
});
