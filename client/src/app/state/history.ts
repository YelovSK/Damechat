import type { BranchHistory } from '@app/api/models';

export const EMPTY_HISTORY: BranchHistory = { after: null, messages: [], summaries: [] };

/** The message before this one, or null if it's the first. */
export function idBefore({ messages }: BranchHistory, id: number | undefined): number | null {
  return messages[messages.findIndex((message) => message.id === id) - 1]?.id ?? null;
}

/** Continues a history with a newer end. Null if they don't connect. */
export function join(history: BranchHistory, end: BranchHistory): BranchHistory | null {
  if (end.after === null) {
    return end;
  }

  const index = history.messages.findIndex((message) => message.id === end.after);
  return index < 0 ? null : { ...end, after: null, messages: [...history.messages.slice(0, index + 1), ...end.messages] };
}
