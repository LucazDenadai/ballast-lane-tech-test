import { checkPassword } from './password-policy';

describe('checkPassword', () => {
  const unmet = (password: string, email = 'ana@x.dev') =>
    checkPassword(password, email)
      .filter((rule) => !rule.met)
      .map((rule) => rule.label);

  it('accepts a password that meets every rule', () => {
    expect(unmet('Correct#Horse9')).toEqual([]);
  });

  it('lists every broken rule at once, like the API (ADR-0004)', () => {
    expect(unmet('')).toEqual([
      '12 to 128 characters',
      'An upper-case letter',
      'A lower-case letter',
      'A digit',
      'A symbol',
    ]);
  });

  it('caps the length at 128 characters', () => {
    expect(unmet(`Aa1#${'x'.repeat(125)}`)).toEqual(['12 to 128 characters']);
  });

  it('treats any Unicode letter or digit like the API, and a space as a symbol', () => {
    expect(unmet('ÉCOLE été 2026')).toEqual([]);
  });

  it('checks each UTF-16 unit like .NET: an astral letter is a symbol, not upper-case', () => {
    expect(unmet('\u{1D400}bcdefghijk1')).toEqual(['An upper-case letter']);
  });

  it('rejects a password containing the email name of 3+ characters, ignoring case', () => {
    expect(unmet('My#JOHN#pass1', 'john@x.com')).toEqual(['Does not contain your email name']);
    expect(unmet('My#Jo#password1', 'jo@x.com')).toEqual([]);
  });
});
