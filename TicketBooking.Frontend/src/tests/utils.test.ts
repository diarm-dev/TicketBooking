import { describe, expect, it } from 'vitest';
import { ApiError } from '../api/client';
import { apiErrorText } from '../i18n/apiErrorText';
import { dictionary } from '../i18n/dictionary';
import { filterEvents, startingPrice, sumPrices, type EventFilters } from '../utils/events';
import { formatMoney, parseApiDate } from '../utils/format';
import { buildSeatLayout, nextSeat, rowName, SEAT_SIZE } from '../utils/seatLayout';
import { daysFromNow, makeEvent } from './testBackend';

const filters: EventFilters = { query: '', type: 'All', venue: '', from: '', maxPrice: null, sort: 'date' };
const names = (change: Partial<EventFilters>) => filterEvents(events, { ...filters, ...change }).map((event) => event.name);
const events = [
  makeEvent('1', { name: 'Verë në Prishtinë', date: daysFromNow(9) }),
  makeEvent('2', { name: 'Derbi', type: 'Match', venue: 'Stadiumi', date: daysFromNow(3) }, [{ price: 10 }]),
  makeEvent('3', { name: 'Kaluar', date: daysFromNow(-1) }),
];

describe('dates and money', () => {
  it('reads API dates without a suffix as UTC', () => {
    expect(parseApiDate('2027-01-16T19:00:00').toISOString()).toBe('2027-01-16T19:00:00.000Z');
    expect(parseApiDate('2027-01-16T19:00:00Z').toISOString()).toBe('2027-01-16T19:00:00.000Z');
  });

  it('formats euros for both languages', () => {
    expect(formatMoney(1234.5, 'sq')).toBe('1.234,50 €');
    expect(formatMoney(48, 'en')).toBe('€48');
  });

  it('adds prices without floating point noise', () => {
    expect(sumPrices([{ price: 0.1 }, { price: 0.2 }])).toBe(0.3);
  });
});

describe('event filters', () => {
  it('hides past events and sorts by date', () => expect(names({})).toEqual(['Derbi', 'Verë në Prishtinë']));
  it('searches name and venue without diacritics', () => {
    expect(names({ query: 'vere' })).toEqual(['Verë në Prishtinë']);
    expect(names({ query: 'STADIUM' })).toEqual(['Derbi']);
  });
  it('filters by category, venue, date and price', () => {
    expect(names({ type: 'Match' })).toEqual(['Derbi']);
    expect(names({ venue: 'Prishtina' })).toEqual(['Verë në Prishtinë']);
    expect(names({ from: daysFromNow(5).slice(0, 10) })).toEqual(['Verë në Prishtinë']);
    expect(names({ maxPrice: 20 })).toEqual(['Derbi']);
  });
  it('sorts by price', () => expect(names({ sort: 'priceDesc' })).toEqual(['Verë në Prishtinë', 'Derbi']));
  it('takes the starting price from seats that are still available', () => {
    expect(startingPrice(makeEvent('x', {}, [{ price: 10, state: 'Sold' }, { price: 25 }]))).toBe(25);
  });
});

describe('seat layout', () => {
  const seats = (standard: number, vip: number) =>
    makeEvent('e', {}, [...Array.from({ length: standard }, () => ({})), ...Array.from({ length: vip }, () => ({ category: 'VIP' as const }))]).seats;

  it.each([
    ['Concert', 120, 36],
    ['Conference', 90, 20],
    ['Match', 170, 44],
    ['Match', 30, 0],
    ['Concert', 1, 0],
    ['Conference', 0, 5],
    ['Match', 300, 300],
  ] as const)('places every %s seat once without overlaps (%i + %i)', (type, standard, vip) => {
    const layout = buildSeatLayout(type, seats(standard, vip));
    expect(new Set(layout.seats.map(({ seat }) => seat.id)).size).toBe(standard + vip);
    for (const [i, a] of layout.seats.entries()) {
      expect(a.x - SEAT_SIZE / 2).toBeGreaterThanOrEqual(0);
      expect(a.x + SEAT_SIZE / 2).toBeLessThanOrEqual(layout.width);
      expect(a.y + SEAT_SIZE / 2).toBeLessThanOrEqual(layout.height + 10);
      const insideVenue =
        a.x > layout.venue.x && a.x < layout.venue.x + layout.venue.width && a.y > layout.venue.y && a.y < layout.venue.y + layout.venue.height;
      expect(insideVenue).toBe(false);
      for (const b of layout.seats.slice(i + 1)) expect(Math.abs(a.x - b.x) >= SEAT_SIZE || Math.abs(a.y - b.y) >= SEAT_SIZE).toBe(true);
    }
  });

  it('is always the same for the same seats', () => {
    const list = seats(40, 10);
    expect(buildSeatLayout('Concert', [...list].reverse())).toEqual(buildSeatLayout('Concert', list));
  });

  it('names rows like a spreadsheet', () => expect([0, 25, 26, 52].map(rowName)).toEqual(['A', 'Z', 'AA', 'BA']));

  it('finds the neighbour in each direction', () => {
    const { seats: placed } = buildSeatLayout('Conference', seats(40, 0));
    const at = (number: number) => placed.find(({ seat }) => seat.number === number)!;
    expect(nextSeat(placed, at(1), 'ArrowRight')?.seat.number).toBe(2);
    expect(nextSeat(placed, at(2), 'ArrowLeft')?.seat.number).toBe(1);
    expect(nextSeat(placed, at(1), 'ArrowLeft')).toBeUndefined();
    expect(nextSeat(placed, nextSeat(placed, at(3), 'ArrowDown')!, 'ArrowUp')?.seat.number).toBe(3);
  });
});

describe('API error texts', () => {
  const t = (key: keyof typeof dictionary.sq, values?: Record<string, string | number>) => `${key}${values ? JSON.stringify(values) : ''}`;
  it.each([
    [409, 'seat 12 is not available', 'error.seatTaken{"number":"12"}'],
    [409, 'too many seats for this event type (max 6)', 'error.tooMany{"max":"6"}'],
    [409, 'booking is not pending (status: Paid)', 'error.notPending'],
    [409, 'email already exists', 'register.errDuplicate'],
    [422, 'payment failed', 'pay.failed'],
    [0, 'backend unavailable', 'error.offline'],
    [400, 'anything', 'error.validation'],
    [500, 'anything', 'error.unknown'],
  ])('translates %i "%s"', (status, message, expected) => expect(apiErrorText(new ApiError(status, message), t)).toBe(expected));
});
