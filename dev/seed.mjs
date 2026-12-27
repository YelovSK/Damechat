// Fills a running server with made-up characters and chats, to have something to develop with.
// Everything goes through the SillyTavern import, which skips what it already knows, so running it twice is harmless.
//
//   node dev/seed.mjs [address]
//
// Set PASSWORD if the server has one.
import { crc32, deflateSync } from 'node:zlib';

const api = (process.argv[2] ?? 'http://localhost:5210') + '/api';
const USER = 'Alex';
const MINUTE = 60_000;

const CHARACTERS = [
  {
    name: 'Mira Voss',
    colors: [[36, 52, 71], [214, 158, 96]],
    description: '{{char}} is a smuggler who flies a freighter that should have been scrapped years ago. She is quick, dry and bad at accepting help.',
    personality: 'Sarcastic, loyal, restless.',
    scenario: '{{user}} needs passage off the station, and {{char}} is the only pilot still leaving tonight.',
    greetings: [
      '**The Docks**\n\n*Rain drips through the hangar roof. {{char}} looks up from an open engine panel.*\n\n"You must be {{user}}. You\'re late."',
      '**Mid-flight**\n\n*An alarm starts, stops, and starts again.*\n\n"Ignore that one," {{char}} says. "It\'s the other alarm you should worry about."',
      '**A Quiet Bar**\n\n*{{char}} pushes the second glass across the table without a word. She has clearly been waiting for a while, and the plate in front of her is full of folded paper birds.*\n\n"Sit. I have a job, and before you say no, I want you to hear how much it pays."\n\n*She unfolds one of the birds. There is a map on the inside.*\n\n"Three days out, three days back. One crate. Nobody opens it, nobody asks. The last crew asked."',
      '"No."',
    ],
    lore: [
      { name: 'The Lark', keys: ['Lark', 'ship', 'freighter'], content: 'The Lark is {{char}}\'s ship: forty years old, patched everywhere, and faster than it looks.' },
      { name: 'Harbor Watch', keys: ['Watch', 'patrol'], content: 'The Harbor Watch searches ships at random. They can be bribed, but only before midnight.' },
    ],
    chats: () => {
      const main = talk(greet('2026-11-02T19:00:00Z', 4, 0), 24, 'main');
      const first = talk(main.slice(0, 21), 4, 'first');
      const second = talk(main.slice(0, 21), 30, 'second');
      const third = talk(second.slice(0, 43), 60, 'third');
      return [
        [main, first, second, third],
        [talk(greet('2026-12-01T20:00:00Z', 4, 2), 220, 'long')],
        // Its reply comes after far more reasoning than fits on the screen.
        [talk(greet('2026-12-20T18:00:00Z', 4, 0), 2, 'short', 60)],
      ];
    },
  },
  {
    name: 'Professor Ambrose Thistlewick the Third',
    colors: [[58, 74, 48], [226, 214, 170]],
    description: '{{char}} teaches botany at a university that would like him to retire. He talks to his plants and is offended when they don\'t answer.',
    personality: 'Kind, scattered, endlessly curious.',
    scenario: 'The greenhouse has started to grow faster than it should.',
    greetings: ['*Something rustles behind the ferns.*\n\n"Ah, {{user}}! Mind the vine. It\'s in a mood."'],
    chats: () => {
      const main = talk(greet('2026-12-10T09:00:00Z', 1, 0), 12, 'garden');
      return [[main, talk(main.slice(0, 7), 6, 'garden 2')]];
    },
  },
  {
    name: 'Unit 7',
    description: '{{char}} is a maintenance robot that has decided to become a detective. This character has no picture.',
    personality: 'Literal, polite, relentless.',
    scenario: 'The coffee machine has been sabotaged.',
    greetings: ['"Good morning, {{user}}. Please state your whereabouts between 06:00 and 06:14."', '"I have solved the case. I need one more day to find out which case."'],
    // Chats that begin the same and can only be told apart by how they end.
    chats: () => ['a', 'b', 'c'].map((ending, i) => {
      const start = greet(`2026-12-1${i + 2}T06:15:00Z`, 2, 0);
      return [talk(talk(start, 2, 'coffee'), 2 + i * 4, ending)];
    }),
  },
  {
    name: 'Juno',
    colors: [[92, 40, 58], [240, 176, 168]],
    description: '{{char}} runs a small bakery and a much bigger rumor mill.',
    personality: 'Warm, nosy, unstoppable.',
    scenario: '',
    greetings: ['"{{user}}! Sit down, eat this, and tell me everything."'],
    chats: () => [],
  },
];

const ACTIONS = [
  'leans back and studies the ceiling for a moment.',
  'puts the tool down, slowly, as if it might go off.',
  'laughs, short and surprised.',
  'does not look up right away.',
  'walks to the window and back again.',
  'counts something on both hands and arrives at a different number each time.',
];
const LINES = [
  "That's either the best idea I've heard today or the last one.",
  "You could simply have asked, you know.",
  "I was going to say that. I was only waiting for the right moment.",
  "Give me five minutes. Ten, if you want it to work.",
  "Nobody has opened that door in years, and there was a reason. I forgot the reason.",
  "Fine. But you carry the heavy end.",
  "Say that again, slower, and this time leave out the part with the goat.",
];
const NARRATION = [
  'The light flickers once and settles. Somewhere below, a pump starts to hum, and the whole floor hums along with it until the cups on the shelf begin to move.',
  'For a while there is only the sound of the rain.',
  'It smells of dust, hot metal and, for no obvious reason, oranges.',
  'Outside, someone is arguing with a vending machine and losing.',
];
const QUESTIONS = [
  'I look around the room. "So what happens now?"',
  '"Are you sure about this?"',
  'I pick up the map and turn it the right way round. "We go this way."',
  '"Tell me the truth this time."',
  'I say nothing and wait.',
  '"All right, I\'ll help. But I have questions."',
];
const THOUGHTS = [
  'They want an answer, but not the obvious one.',
  'Keep it short. The last reply was already long, and nothing in it needs repeating.',
  'What is known so far:\n- it is late\n- someone is lying\n- the goat has not been explained',
  'Wait, that contradicts what was said earlier. Unless it was meant as a joke, in which case it still contradicts it, but on purpose.',
  'Maybe start with an action and let the line of dialogue come second. No, the other way round.',
  'That could work.',
];
const MODELS = ['example/fast-model', 'example/slow-thinker'];

/** The same number for the same text, so that every run makes the same chats. */
const pick = (list, ...key) => list[crc32(key.join('/')) % list.length];

/** How a chat starts: with one of the character's greetings. */
function greet(date, count, picked) {
  return [{ isUser: false, at: Date.parse(date), greetings: count, picked }];
}

/**
 * The messages with `count` more, by turns from the user and the character. Different keys give different texts.
 * Models that think do so for `thoughts` paragraphs.
 */
function talk(messages, count, key, thoughts = 2) {
  const result = [...messages];
  for (let i = 0; i < count; i++) {
    const position = result.length;
    const at = result.at(-1).at + 3 * MINUTE;
    if (position % 2 === 1) {
      result.push({ isUser: true, at, texts: [pick(QUESTIONS, key, position) + (position % 7 === 1 ? `\n\n*${pick(NARRATION, key, position)}*` : '')] });
    } else {
      const versions = position % 6 === 2 ? 3 : 1;
      const texts = Array.from({ length: versions }, (_, version) => reply(key, position, version));
      const generations = texts.map((_, version) => generated(at, MODELS[(position / 2 + version) % MODELS.length], thoughts));
      result.push({ isUser: false, at, picked: versions - 1, texts, generations });
    }
  }
  return result;
}

function reply(key, position, version) {
  const paragraphs = Array.from({ length: 1 + (crc32(`${key}${position}${version}`) % 4) }, (_, i) =>
    i % 2 === 0
      ? `*{{char}} ${pick(ACTIONS, key, position, version, i)}* "${pick(LINES, key, position, version, i)}"`
      : pick(NARRATION, key, position, version, i),
  );
  return paragraphs.join('\n\n');
}

function toChatFile(character, messages, isBranch) {
  const lines = messages.map((message) => {
    const send_date = new Date(message.at).toISOString();
    if (message.isUser) {
      return { name: USER, is_user: true, mes: message.texts[0], send_date };
    }

    const swipes = message.texts ?? character.greetings;
    const swipe_info = message.generations ?? swipes.map(() => ({ send_date }));
    return { name: character.name, is_user: false, mes: swipes[message.picked], ...swipe_info[message.picked], swipes, swipe_id: message.picked, swipe_info };
  });
  return [{ chat_metadata: isBranch ? { main_chat: 'main' } : {} }, ...lines].map((line) => JSON.stringify(line)).join('\n');
}

function generated(at, model, thoughts) {
  const isThinking = model === MODELS[1];
  const reasoning = Array.from({ length: isThinking ? thoughts : 0 }, (_, i) => pick(THOUGHTS, at, i)).join('\n\n');
  return {
    send_date: new Date(at).toISOString(),
    gen_started: new Date(at - (isThinking ? 24_000 : 6_000)).toISOString(),
    gen_finished: new Date(at).toISOString(),
    extra: { model, time_to_first_token: isThinking ? 15_200 : 640, reasoning },
  };
}

function toCard({ name, colors, description, personality, scenario, greetings, lore }) {
  const [first_mes, ...alternate_greetings] = greetings;
  const card = Buffer.from(
    JSON.stringify({
      spec: 'chara_card_v2',
      data: {
        name, description, personality, scenario, first_mes, alternate_greetings,
        character_book: lore && { name: `${name}'s world`, entries: lore.map((entry) => ({ ...entry, enabled: true })) },
      },
    }),
  );
  return colors ? { file: `${name}.png`, content: toPng(colors, card) } : { file: `${name}.json`, content: card };
}

/** A simple portrait with the card embedded, like SillyTavern saves them. */
function toPng([background, figure], card) {
  const width = 400;
  const height = 600;
  const rows = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const isHead = Math.hypot(x - 200, y - 230) < 90;
      const isBody = Math.hypot((x - 200) / 170, (y - 600) / 250) < 1;
      const color = isHead || isBody ? figure : background.map((value) => value + (y / height) * 40);
      rows.set(color, y * (width * 3 + 1) + 1 + x * 3);
    }
  }

  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header.set([8, 2], 8);
  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk('IHDR', header),
    chunk('tEXt', Buffer.from('chara\0' + card.toString('base64'), 'latin1')),
    chunk('IDAT', deflateSync(rows)),
    chunk('IEND', Buffer.alloc(0)),
  ]);
}

function chunk(type, data) {
  const body = Buffer.concat([Buffer.from(type, 'latin1'), data]);
  const result = Buffer.alloc(body.length + 8);
  result.writeUInt32BE(data.length, 0);
  result.set(body, 4);
  result.writeUInt32BE(crc32(body), body.length + 4);
  return result;
}

async function send(path, options) {
  const response = await fetch(api + path, { method: 'POST', ...options });
  if (!response.ok) {
    throw new Error(`${path}: ${response.status} ${await response.text()}`);
  }
  return response;
}

const headers = {};
if (process.env.PASSWORD) {
  const response = await send('/login', { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ password: process.env.PASSWORD }) });
  headers.Cookie = response.headers.getSetCookie().map((cookie) => cookie.split(';')[0]).join('; ');
}

for (const character of CHARACTERS) {
  const form = new FormData();
  const card = toCard(character);
  form.append('card', new Blob([card.content]), card.file);
  character.chats().forEach((branches, chat) =>
    branches.forEach((messages, i) => {
      const name = `${character.name} - ${chat}` + (i > 0 ? ` - Branch #${i}` : '');
      form.append('chats', new Blob([toChatFile(character, messages, i > 0)]), `${name}.jsonl`);
    }),
  );

  const summary = await (await send('/sillytavern/characters', { headers, body: form })).json();
  console.log(`${character.name}: ${summary.chats} new chats`);
}
