/** Whether every word of the query is in one of the texts. An empty query matches everything. */
export function matches(query: string, texts: (string | null)[]): boolean {
  const all = texts.join('\n').toLowerCase();
  return query
    .toLowerCase()
    .split(/\s+/)
    .every((word) => all.includes(word));
}
