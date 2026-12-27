import assert from 'node:assert/strict';
import { test } from 'node:test';
import { parseProse, type ProseSpan } from './prose.ts';

/** Dialogue in <>, italics in //, bold in __, paragraphs separated by |. */
function render(text: string): string {
  return parseProse(text).map(renderParagraph).join('|');
}

function renderParagraph(spans: ProseSpan[]): string {
  return spans
    .map((span) => {
      const styled = (span.isItalic ? '/' : '') + (span.isBold ? '_' : '');
      const content = styled + span.text + [...styled].reverse().join('');
      return span.isDialogue ? `<${content}>` : content;
    })
    .join('');
}

const cases: [name: string, text: string, expected: string][] = [
  ['quotes are dialogue', '"Hi," she said. “Bye.”', '<"Hi,"> she said. <“Bye.”>'],
  ['without quotes, plain text is dialogue', '*She waves.* Hi!', '/She waves./< Hi!>'],
  ['asterisks stay narration next to quotes', '*She waves.* "Hi!"', '/She waves./ <"Hi!">'],
  ['emphasis inside a quote is still dialogue', '"I *hate* it."', '<"I ></hate/>< it.">'],
  ['a quote inside narration', '*She says "hi" softly*', '/She says /</"hi"/>/ softly/'],
  ['paragraphs share one style', 'She waits.\n\n"Hi."\n \n\nShe leaves.', 'She waits.|<"Hi.">|She leaves.'],
  ['bold', 'A **loud** bang', '<A ><_loud_>< bang>'],
  ['a quote still being written', 'She said "I thi', 'She said <"I thi>'],
  ['an unclosed quote ends with its line', '"Hi\nShe left.', '<"Hi>\nShe left.'],
  ['narration still being written', '"Hi." *She wav', '<"Hi."> /She wav/'],
  ['unclosed asterisks before the last line are left alone', '*open\nHi', '<*open\nHi>'],
  ['asterisks between spaces are left alone', '2 * 3 * 4', '<2 * 3 * 4>'],
  ['empty text', '', ''],
];

for (const [name, text, expected] of cases) {
  test(name, () => assert.equal(render(text), expected));
}
