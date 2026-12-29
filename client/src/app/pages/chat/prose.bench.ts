import { bench, do_not_optimize, run } from 'mitata';
import { type Paragraph, parseProse } from './prose.ts';

const LENGTHS = [1_000, 2_000, 4_000, 8_000];
const CHUNK_LENGTH = 4;

const REPLY =
  '*She leans on the counter and **grins**, tapping the glass.* "You again? I *knew* you would be back."\n\n' +
  'The rain keeps drumming on the window. “Sit down,” she says, “before I change my mind.”\n\n';

// Slow in a parser that searches the rest of the line for the end of every **.
const UNCLOSED_BOLD = '**a ';

function repeatTo(length: number, text: string): string {
  return text.repeat(Math.ceil(length / text.length)).slice(0, length);
}

function prefixes(text: string): string[] {
  const count = Math.ceil(text.length / CHUNK_LENGTH);
  return Array.from({ length: count }, (_, i) => text.slice(0, (i + 1) * CHUNK_LENGTH));
}

bench('finished reply, $length chars', function* (state: { get(name: string): number }) {
  const text = repeatTo(state.get('length'), REPLY);
  yield () => do_not_optimize(parseProse(text));
}).args('length', LENGTHS);

bench('streamed reply, $length chars', function* (state: { get(name: string): number }) {
  const updates = prefixes(repeatTo(state.get('length'), REPLY));
  yield () => {
    let paragraphs: Paragraph[] = [];
    for (const text of updates) paragraphs = parseProse(text, paragraphs);
    do_not_optimize(paragraphs);
  };
}).args('length', LENGTHS);

bench('unclosed bold, $length chars', function* (state: { get(name: string): number }) {
  const text = repeatTo(state.get('length'), UNCLOSED_BOLD);
  yield () => do_not_optimize(parseProse(text));
}).args('length', LENGTHS);

await run();
