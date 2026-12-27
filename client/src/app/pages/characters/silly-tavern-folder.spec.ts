import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readFolder } from './silly-tavern-folder.ts';

function file(path: string): File {
  return { name: path.split('/').at(-1), webkitRelativePath: path } as File;
}

test('chats go to the card their folder is named after', () => {
  const { characters, orphans } = readFolder(
    [
      'default-user/chats/Mira1/a.jsonl',
      'default-user/chats/Mira1/a - Branch #1.jsonl',
      'default-user/chats/Gone/b.jsonl',
      'default-user/characters/Mira.png',
      'default-user/characters/Mira1.png',
      'default-user/characters/Mira/happy.png',
      'default-user/group chats/c.jsonl',
      'default-user/secrets.json',
    ].map(file),
  );

  assert.deepEqual(
    characters.map(({ card, chats }) => [card.name, chats.length]),
    [
      ['Mira.png', 0],
      ['Mira1.png', 2],
    ],
  );
  assert.deepEqual(orphans, ['Gone']);
});
