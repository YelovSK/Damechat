export interface ProseSpan {
  text: string;
  /** Spoken words, as opposed to narration. */
  isDialogue: boolean;
  isItalic: boolean;
  isBold: boolean;
}

export interface Paragraph {
  /** Where it starts in the whole text. */
  start: number;
  spans: ProseSpan[];
}

export interface Prose {
  text: string;
  /** Whether text without any markup counts as spoken. */
  isPlainDialogue: boolean;
  paragraphs: Paragraph[];
}

const ITALIC = 1;
const BOLD = 2;
const QUOTE = 4;

/** A place where styles turn on or off. The text it covers is left out. */
interface Mark {
  start: number;
  end: number;
  /** The styles to toggle. With none of them, the mark is ordinary text. */
  styles: number;
}

/**
 * Splits a text into paragraphs, and those into spans of one style.
 *
 * Tells dialogue from narration in the two styles role play is written in: "Hi," she said, or *She waves.* Hi!
 * Text in asterisks is narration in both. The rest is narration only if there are quotes to tell it apart from.
 *
 * Continues from `previous` if the text only got longer, as it does while a reply is streaming in.
 */
export function parseProse(text: string, previous?: Prose): Prose {
  // Slicing and comparing is a lot faster than startsWith.
  if (!previous || text.slice(0, previous.text.length) !== previous.text) {
    return parseFrom(0, text, !hasQuote(text), []);
  }

  if (previous.isPlainDialogue && hasQuote(text.slice(previous.text.length))) {
    return parseFrom(0, text, false, []);
  }
  const finished = finishedParagraphs(previous);
  return parseFrom(previous.paragraphs[finished.length].start, text, previous.isPlainDialogue, finished);
}

/** The paragraphs that stay the same no matter what text comes next. */
function finishedParagraphs({ text, paragraphs }: Prose): Paragraph[] {
  // The blank lines between two paragraphs can still grow until the second one has some text.
  const isLastBlank = isBlank(text.slice(paragraphs.at(-1)!.start));
  return paragraphs.slice(0, isLastBlank && paragraphs.length > 1 ? -2 : -1);
}

/** Parses the text from `start` on and adds it to the paragraphs before that. */
function parseFrom(start: number, text: string, isPlainDialogue: boolean, paragraphs: Paragraph[]): Prose {
  const rest = text.slice(start);
  let end = 0;
  for (const blankLines of rest.matchAll(/\n\s*\n/g)) {
    add(end, blankLines.index);
    end = blankLines.index + blankLines[0].length;
  }
  add(end, rest.length);
  return { text, isPlainDialogue, paragraphs };

  function add(from: number, to: number): void {
    paragraphs.push({ start: start + from, spans: parseParagraph(rest.slice(from, to), isPlainDialogue) });
  }
}

function hasQuote(text: string): boolean {
  return /["“]/.test(text);
}

function parseParagraph(text: string, isPlainDialogue: boolean): ProseSpan[] {
  const spans: ProseSpan[] = [];
  let styles = 0;
  let start = 0;
  for (const mark of findMarks(text)) {
    if (!mark.styles) continue;
    add(mark.start);
    start = mark.end;
    styles ^= mark.styles;
  }
  add(text.length);
  return spans;

  function add(end: number): void {
    if (start === end) return;
    const isItalic = (styles & ITALIC) !== 0;
    spans.push({
      text: text.slice(start, end),
      isDialogue: (styles & QUOTE) !== 0 || (isPlainDialogue && !isItalic),
      isItalic,
      isBold: (styles & BOLD) !== 0,
    });
  }
}

/**
 * Finds all marks in one pass. Asterisks that open a style stay ordinary text until their end turns up.
 *
 * Any markup may be missing its end at the end of the text, because the reply can still be streaming in.
 * None reaches past its line, and what opens inside other markup has to end inside of it.
 */
function findMarks(text: string): Mark[] {
  const marks: Mark[] = [];
  const end = text.trimEnd().length;
  let italic: Mark | undefined;
  let bold: Mark | undefined;
  let quote: Mark | undefined;

  for (let i = 0; i < end; i++) {
    switch (text.charCodeAt(i)) {
      case 0x2a: {
        const start = i;
        while (text.charCodeAt(i + 1) === 0x2a) i++;
        readAsterisks(start, i + 1);
        break;
      }
      case 0x22: // "
        if (quote) closeQuote(i + 1);
        else quote = mark(i, i, QUOTE);
        break;
      case 0x201c: // “
        quote ??= mark(i, i, QUOTE);
        break;
      case 0x201d: // ”
        if (quote) closeQuote(i + 1);
        break;
      case 0x0a:
        if (quote) closeQuote(i);
        italic = bold = undefined;
        break;
    }
  }

  if (italic) italic.styles = ITALIC;
  if (bold) bold.styles = BOLD;
  return marks;

  function readAsterisks(start: number, stop: number): void {
    const canOpen = !isBlank(text.charAt(stop));
    if (!isBlank(text.charAt(start - 1))) {
      // At the end of the text, asterisks may still be missing.
      const isAtEnd = stop === text.length;
      if (italic && bold && italic.start > bold.start && (isAtEnd || stop - start >= 3)) {
        closeItalic(start, ++start);
      }
      if (bold && stop - start >= 2) {
        closeBold(start, (start += 2));
      } else if (bold && isAtEnd && start < stop) {
        closeBold(start, ++start);
      }
      // Two asterisks inside italics are bold text starting, if they can be.
      if (italic && start < stop && !(canOpen && stop - start === 2)) {
        closeItalic(start, ++start);
      }
    }

    if (!canOpen) return;
    if ((stop - start) % 2 === 1) italic = mark(start, ++start, 0);
    if (stop - start >= 2) bold = mark(start, start + 2, 0);
  }

  function closeItalic(start: number, end: number): void {
    // In *** both open at once, so neither is inside the other.
    if (bold && bold.start > italic!.end) bold = undefined;
    italic!.styles = ITALIC;
    italic = undefined;
    mark(start, end, ITALIC);
  }

  function closeBold(start: number, end: number): void {
    if (italic && italic.start > bold!.start) italic = undefined;
    bold!.styles = BOLD;
    bold = undefined;
    mark(start, end, BOLD);
  }

  function closeQuote(end: number): void {
    if (italic && italic.start > quote!.start) italic = undefined;
    if (bold && bold.start > quote!.start) bold = undefined;
    quote = undefined;
    mark(end, end, QUOTE);
  }

  function mark(start: number, end: number, styles: number): Mark {
    const added = { start, end, styles };
    marks.push(added);
    return added;
  }
}

/** Also true for the empty string, which is what comes before and after the text. */
function isBlank(text: string): boolean {
  return text.trim() === '';
}
