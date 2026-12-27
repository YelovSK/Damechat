export interface CharacterFiles {
  card: File;
  chats: File[];
}

export interface SillyTavernFolder {
  characters: CharacterFiles[];
  /** Names of chat folders that belong to no card. */
  orphans: string[];
}

const CARD = /(?:^|\/)characters\/([^/]+)\.png$/i;
const CHAT = /(?:^|\/)chats\/([^/]+)\/[^/]+\.jsonl$/i;

/** Finds the cards in SillyTavern's user folder, and their chats in the folders named after them. */
export function readFolder(files: File[]): SillyTavernFolder {
  const cards = new Map<string, CharacterFiles>();
  for (const card of files) {
    const name = CARD.exec(card.webkitRelativePath)?.[1];
    if (name) {
      cards.set(name, { card, chats: [] });
    }
  }

  const orphans = new Set<string>();
  for (const chat of files) {
    const name = CHAT.exec(chat.webkitRelativePath)?.[1];
    if (name) {
      const owner = cards.get(name);
      if (owner) {
        owner.chats.push(chat);
      } else {
        orphans.add(name);
      }
    }
  }

  return { characters: [...cards.values()], orphans: [...orphans] };
}
