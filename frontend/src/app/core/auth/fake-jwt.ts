import { trimEnd } from '../../shared/strings';

/** Test helper: an unsigned JWT with the claims the Users API puts in its tokens (ADR-0004). */
export function fakeJwt(claims: {
  sub?: string;
  name?: string;
  email?: string;
  exp?: number;
}): string {
  const encode = (value: object) =>
    trimEnd(
      btoa(String.fromCodePoint(...new TextEncoder().encode(JSON.stringify(value))))
        .replaceAll('+', '-')
        .replaceAll('/', '_'),
      '=',
    );
  return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(claims)}.signature`;
}

/** Seconds since the epoch, one hour from now: a token that has not expired. */
export const inOneHour = () => Math.floor(Date.now() / 1000) + 3600;
