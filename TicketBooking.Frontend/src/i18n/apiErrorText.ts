import { ApiError } from '../api/client';
import type { Translate } from './context';
import type { TextKey } from './dictionary';

const exact: Record<string, TextKey> = {
  'email already exists': 'register.errDuplicate',
  'event not found': 'error.eventNotFound',
  'customer not found': 'error.customerNotFound',
  'booking not found': 'error.bookingNotFound',
  'payment failed': 'pay.failed',
  'event has already passed': 'error.past',
  'booking is already cancelled': 'error.alreadyCancelled',
};

/** Turns the backend error messages into text for the customer. */
export function apiErrorText(error: unknown, t: Translate): string {
  if (!(error instanceof ApiError)) return t('error.unknown');
  if (error.status === 0) return t('error.offline');
  if (error.message in exact) return t(exact[error.message]);

  const seat = /^seat (\d+) is not available$/.exec(error.message);
  if (seat) return t('error.seatTaken', { number: seat[1] });
  const limit = /\(max (\d+)\)$/.exec(error.message);
  if (limit) return t('error.tooMany', { max: limit[1] });
  if (error.message.startsWith('booking is not pending')) return t('error.notPending');

  if (error.status === 400) return t('error.validation');
  if (error.status === 409) return t('error.conflict');
  return t('error.unknown');
}
