import assert from 'node:assert/strict';
import { test } from 'node:test';
import { eventReader } from './server-events.ts';

test('returns each event once, as soon as it is complete', () => {
  const read = eventReader<{ text: string }>();
  const all = 'data: {"text":"a\\n\\nb"}\n\ndata: {"text":"c"}\n\ndata: {"text":"d"}\n\n';

  const texts = [0, 10, 24, 30, all.length - 1, all.length, all.length].map((length) => read(all.slice(0, length)).map((event) => event.text));

  assert.deepEqual(texts.flat(), ['a\n\nb', 'c', 'd']);
  assert.deepEqual(texts.at(-2), ['d']);
  assert.deepEqual(texts.at(-1), []);
});
