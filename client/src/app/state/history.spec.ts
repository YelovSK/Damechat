import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { BranchHistory, Message } from '@app/api/models';
import { EMPTY_HISTORY, idBefore, join } from './history.ts';

const history = (after: number | null, ...ids: number[]): BranchHistory => ({
  after,
  messages: ids.map((id) => ({ id }) as Message),
  summaries: [],
});

const joinedIds = (a: BranchHistory, b: BranchHistory) => join(a, b)?.messages.map((message) => message.id);

test('replaces everything after the message both have', () => {
  assert.deepEqual(joinedIds(history(null, 1, 2, 3), history(2, 4, 5)), [1, 2, 4, 5]);
});

test('cuts off what was deleted', () => {
  assert.deepEqual(joinedIds(history(null, 1, 2, 3), history(1)), [1]);
});

test('takes a whole history as it is', () => {
  assert.deepEqual(joinedIds(history(null, 1, 2), history(null, 7, 8)), [7, 8]);
});

test('keeps the messages it already had, so that they are not drawn again', () => {
  const old = history(null, 1, 2);
  assert.equal(join(old, history(1, 3))!.messages[0], old.messages[0]);
});

test("doesn't join what doesn't connect", () => {
  assert.equal(join(history(null, 1, 2), history(9, 10)), null);
});

test('finds the message before another', () => {
  assert.equal(idBefore(history(null, 1, 2, 3), 3), 2);
  assert.equal(idBefore(history(null, 1, 2, 3), 1), null);
  assert.equal(idBefore(EMPTY_HISTORY, undefined), null);
});
