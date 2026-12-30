const SEPARATOR = '\n\n';
const PREFIX = 'data: ';

/** Reads events that consist of one line of JSON. Expects everything received so far each time, and returns what is new. */
export function eventReader<T>(): (received: string) => T[] {
  let start = 0;
  return (received) => {
    const end = received.lastIndexOf(SEPARATOR);
    if (end < start) {
      return [];
    }

    const events = received.slice(start, end).split(SEPARATOR);
    start = end + SEPARATOR.length;
    return events.map((event) => JSON.parse(event.slice(PREFIX.length)));
  };
}
