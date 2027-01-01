import type { Language } from '../i18n/dictionary';

const locales: Record<Language, string> = { sq: 'sq-AL', en: 'en-GB' };
const ALBANIAN_MONTHS = ['janar', 'shkurt', 'mars', 'prill', 'maj', 'qershor', 'korrik', 'gusht', 'shtator', 'tetor', 'nëntor', 'dhjetor'];
const ALBANIAN_DAYS = ['e diel', 'e hënë', 'e martë', 'e mërkurë', 'e enjte', 'e premte', 'e shtunë'];

/** The API stores UTC, but values read back from SQLite arrive without the "Z" suffix. */
export function parseApiDate(value: string): Date {
  return new Date(/(Z|[+-]\d{2}:\d{2})$/.test(value) ? value : `${value}Z`);
}

export function formatMoney(amount: number, language: Language): string {
  const digits = Number.isInteger(amount) ? 0 : 2;
  const number = new Intl.NumberFormat(language === 'sq' ? 'de-DE' : locales.en, {
    minimumFractionDigits: digits,
    maximumFractionDigits: 2,
  }).format(amount);
  return language === 'sq' ? `${number} €` : `€${number}`;
}

// Albanian names are spelled out because not every browser ships Albanian date data.
export function formatDate(value: string, language: Language, withWeekday = false): string {
  const date = parseApiDate(value);
  if (language === 'sq') {
    const day = `${date.getDate()} ${ALBANIAN_MONTHS[date.getMonth()]} ${date.getFullYear()}`;
    return withWeekday ? `${ALBANIAN_DAYS[date.getDay()]}, ${day}` : day;
  }
  return new Intl.DateTimeFormat(locales.en, {
    weekday: withWeekday ? 'long' : undefined,
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(date);
}

export function formatTime(value: string): string {
  return new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit' }).format(parseApiDate(value));
}

export function monthShort(value: string, language: Language): string {
  const month = parseApiDate(value).getMonth();
  return language === 'sq'
    ? ALBANIAN_MONTHS[month].slice(0, 3)
    : new Intl.DateTimeFormat(locales.en, { month: 'short' }).format(parseApiDate(value));
}

export const shortId = (id: string) => id.slice(0, 8).toUpperCase();
