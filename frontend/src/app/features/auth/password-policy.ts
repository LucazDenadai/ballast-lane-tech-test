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

/** Lengths count UTF-16 code units, like .NET strings; letters and digits are Unicode-aware, like char.IsX. */
export function checkPassword(password: string, email: string): PasswordRule[] {
  const at = email.indexOf('@');
  const emailName = at > 0 ? email.slice(0, at).trim().toLowerCase() : '';

  return [
    {
      label: `${PASSWORD_MIN_LENGTH} to ${PASSWORD_MAX_LENGTH} characters`,
      met: password.length >= PASSWORD_MIN_LENGTH && password.length <= PASSWORD_MAX_LENGTH,
    },
    { label: 'An upper-case letter', met: /\p{Lu}/u.test(password) },
    { label: 'A lower-case letter', met: /\p{Ll}/u.test(password) },
    { label: 'A digit', met: /\p{Nd}/u.test(password) },
    { label: 'A symbol', met: /[^\p{L}\p{Nd}]/u.test(password) },
    {
      label: 'Does not contain your email name',
      met:
        emailName.length < MIN_EMAIL_NAME_TO_CHECK || !password.toLowerCase().includes(emailName),
    },
  ];
}
