/** Drops trailing copies of one character; a loop, so no regular expression can backtrack. */
export function trimEnd(value: string, char: string): string {
  let end = value.length;
  while (end > 0 && value[end - 1] === char) {
    end--;
  }
  return value.slice(0, end);
}
