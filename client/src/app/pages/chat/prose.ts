export interface ProseSpan {
  text: string;
  /** Spoken words, as opposed to narration. */
  isDialogue: boolean;
  isItalic: boolean;
  isBold: boolean;
}

type Style = Omit<ProseSpan, 'text'>;

export interface Paragraph {
  source: string;
  /** Whether text without any markup counts as spoken. */
  isPlainDialogue: boolean;
  spans: ProseSpan[];
}

// Quotes and italics may be missing their end, because the reply can still be streaming in. Neither reaches past its line.
const MARKUP =
  /\*\*(?<bold>\S(?:.*?\S)?)\*\*|\*(?<italic>[^\s*](?:[^*\n]*[^\s*])?)(?:\*|(?=\s*$))|(?<open>["“])(?<quote>[^"”\n]*)(?<close>["”]?)/g;

/**
 * Splits a text into paragraphs, and those into spans of one style.
 *
 * Tells dialogue from narration in the two styles role play is written in: "Hi," she said, or *She waves.* Hi!
 * Text in asterisks is narration in both. The rest is narration only if there are quotes to tell it apart from.
 *
 * Takes over the paragraphs that haven't changed since `previous`, which are most of them while a reply is streaming in.
 */
export function parseProse(text: string, previous: readonly Paragraph[] = []): Paragraph[] {
  const isPlainDialogue = !/["“]/.test(text);
  return text.split(/\n\s*\n/).map((source, index) => {
    const known = previous[index];
    return known?.source === source && known.isPlainDialogue === isPlainDialogue
      ? known
      : { source, isPlainDialogue, spans: parseParagraph(source, isPlainDialogue) };
  });
}

function parseParagraph(paragraph: string, isPlainDialogue: boolean): ProseSpan[] {
  const spans: ProseSpan[] = [];
  parse(paragraph, { isDialogue: isPlainDialogue, isItalic: false, isBold: false }, false);
  return spans;

  function parse(part: string, style: Style, isInQuote: boolean): void {
    let end = 0;
    for (const match of part.matchAll(MARKUP)) {
      add(part.slice(end, match.index), style);
      end = match.index + match[0].length;

      const { bold, italic, open, quote, close } = match.groups!;
      if (bold !== undefined) {
        parse(bold, { ...style, isBold: true }, isInQuote);
      } else if (italic !== undefined) {
        parse(italic, { ...style, isItalic: true, isDialogue: isInQuote }, isInQuote);
      } else {
        const spoken = { ...style, isDialogue: true };
        add(open, spoken);
        parse(quote, spoken, true);
        add(close, spoken);
      }
    }

    add(part.slice(end), style);
  }

  function add(added: string, style: Style): void {
    const last = spans.at(-1);
    if (last && last.isDialogue === style.isDialogue && last.isItalic === style.isItalic && last.isBold === style.isBold) {
      last.text += added;
    } else if (added) {
      spans.push({ text: added, ...style });
    }
  }
}
