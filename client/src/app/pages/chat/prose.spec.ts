import assert from 'node:assert/strict';
import { test } from 'node:test';
import { type Paragraph, parseProse, type Prose } from './prose.ts';

/** Dialogue in <>, italics in //, bold in __, paragraphs separated by |. */
function render(text: string): string {
  return parseProse(text).paragraphs.map(renderParagraph).join('|');
}

function renderParagraph({ spans }: Paragraph): string {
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
  ['bold inside italics', '*The **old** house* "Hi."', '/The //_old_// house/ <"Hi.">'],
  ['italics that start with bold', '***Rain** falls.* "Hi."', '/_Rain_// falls./ <"Hi.">'],
  ['italics that end with bold', '*Falling **rain*** "Hi."', '/Falling //_rain_/ <"Hi.">'],
  ['italics inside bold', '**so *very* loud**', '<_so _>/_very_/<_ loud_>'],
  ['bold that ends with italics', '**so *loud***', '<_so _>/_loud_/'],
  ['bold that ends with italics, with part of their end written', '"Hi." **so *loud**', '<"Hi."> _so _/_loud_/'],
  ['bold and italic at once', '***both*** "Hi."', '/_both_/ <"Hi.">'],
  ['bold still being written', '"Hi." A **lou', '<"Hi."> A _lou_'],
  ['bold with half of its end written', '"Hi." A **loud*', '<"Hi."> A _loud_'],
  ['bold still being written inside italics', '"Hi." *The **ol', '<"Hi."> /The //_ol_/'],
  ['bold with half of its end written inside italics', '"Hi." *The **old*', '<"Hi."> /The //_old_/'],
  ['bold and italic still being written', '"Hi." ***bo', '<"Hi."> /_bo_/'],
  ['bold and italic with part of their end written', '"Hi." ***both**', '<"Hi."> /_both_/'],
  ['a line of asterisks is left alone', 'Hi\n***\nBye', '<Hi\n***\nBye>'],
  ['only asterisks', '*****', '<*****>'],
  ['a quote still being written', 'She said "I thi', 'She said <"I thi>'],
  ['an unclosed quote ends with its line', '"Hi\nShe left.', '<"Hi>\nShe left.'],
  ['narration still being written', '"Hi." *She wav', '<"Hi."> /She wav/'],
  ['unclosed asterisks before the last line are left alone', '*open\nHi', '<*open\nHi>'],
  ['asterisks between spaces are left alone', '2 * 3 * 4', '<2 * 3 * 4>'],
  ['an asterisk right before the end of a quote is left alone', '"Hi *" she said', '<"Hi *"> she said'],
  ['an unclosed asterisk inside a quote is left alone', '"2*3" she said', '<"2*3"> she said'],
  ['unclosed bold inside a quote is left alone', '"a**b" she said', '<"a**b"> she said'],
  ['an unclosed asterisk in an unclosed quote is left alone', '"*open\nHi"', '<"*open>\nHi<">'],
  ['unclosed italics end with the bold around them', '**bold *italic** more', '<_bold *italic_>< more>'],
  ['unclosed bold ends with the italics around it', '*italic **bold* more', '/italic **bold/< more>'],
  ['bold outlasts italics that start with it', '***both* rest**', '/_both_/<_ rest_>'],
  ['an asterisk after bold text is not half of its end once more follows', '"Hi." **loud* ', '<"Hi."> _loud* _'],
  ['empty text', '', ''],
];

for (const [name, text, expected] of cases) {
  test(name, () => assert.equal(render(text), expected));
}

test('text that streams in looks the same as if it were parsed at once', () => {
  for (const [, text] of cases) {
    let prose: Prose | undefined;
    for (let length = 0; length <= text.length; length++) {
      const written = text.slice(0, length);
      prose = parseProse(written, prose);
      assert.deepEqual(prose, parseProse(written));
    }
  }
});

test('only paragraphs that changed are parsed again', () => {
  const before = parseProse('"Hi."\n\nShe wa');
  const after = parseProse('"Hi."\n\nShe waits.', before);
  assert.equal(after.paragraphs[0], before.paragraphs[0]);
  assert.notEqual(after.paragraphs[1], before.paragraphs[1]);
});
