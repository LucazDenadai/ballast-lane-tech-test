/**
 * The password policy of ADR-0004, mirrored from the API's PasswordPolicy for instant feedback.
 * The API stays the authority: it also rejects common passwords, which this list does not check.
 */
export const PASSWORD_MIN_LENGTH = 12;
export const PASSWORD_MAX_LENGTH = 128;

/** Shorter email names (jo@x.com) would forbid too many unrelated passwords, as in the API. */
const MIN_EMAIL_NAME_TO_CHECK = 3;

export interface PasswordRule {
  label: string;
  met: boolean;
}

/** Lengths and character classes count UTF-16 code units, like .NET strings and char.IsX. */
export function checkPassword(password: string, email: string): PasswordRule[] {
  const at = email.indexOf('@');
  const emailName = at > 0 ? email.slice(0, at).trim().toLowerCase() : '';
  // Per UTF-16 unit, like .NET's char.IsX: a lone surrogate is neither a letter nor a digit.
  const anyUnit = (pattern: RegExp) =>
    Array.from({ length: password.length }, (_, i) => password[i]).some((unit) =>
      pattern.test(unit),
    );

  return [
    {
      label: `${PASSWORD_MIN_LENGTH} to ${PASSWORD_MAX_LENGTH} characters`,
      met: password.length >= PASSWORD_MIN_LENGTH && password.length <= PASSWORD_MAX_LENGTH,
    },
    { label: 'An upper-case letter', met: anyUnit(/\p{Lu}/u) },
    { label: 'A lower-case letter', met: anyUnit(/\p{Ll}/u) },
    { label: 'A digit', met: anyUnit(/\p{Nd}/u) },
    { label: 'A symbol', met: anyUnit(/[^\p{L}\p{Nd}]/u) },
    {
      label: 'Does not contain your email name',
      met:
        emailName.length < MIN_EMAIL_NAME_TO_CHECK || !password.toLowerCase().includes(emailName),
    },
  ];
}
