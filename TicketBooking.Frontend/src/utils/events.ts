import type { EventItem, EventType, Seat, SeatCategory } from '../types/api';
import { parseApiDate } from './format';

/** Shown to guide the customer. The backend event policies decide. */
export const MAX_SEATS: Record<EventType, number> = { Concert: 6, Conference: 10, Match: 4 };

export const EVENT_TYPES: EventType[] = ['Concert', 'Conference', 'Match'];

export const isPast = (event: Pick<EventItem, 'date'>, now = new Date()) => parseApiDate(event.date) <= now;

export const availableSeats = (event: EventItem) => event.seats.filter((seat) => seat.state === 'Available');

export function startingPrice(event: EventItem): number {
  const available = availableSeats(event);
  return Math.min(...(available.length > 0 ? available : event.seats).map((seat) => seat.price));
}

export function categorySummary(event: EventItem, category: SeatCategory) {
  const seats = event.seats.filter((seat) => seat.category === category);
  const prices = [...new Set(seats.map((seat) => seat.price))].sort((a, b) => a - b);
  return { total: seats.length, available: seats.filter((seat) => seat.state === 'Available').length, prices };
}

/** The seats with the given ids, in the order of their numbers. */
export const seatsById = (event: EventItem, ids: string[]) =>
  event.seats.filter((seat) => ids.includes(seat.id)).sort((a, b) => a.number - b.number);

export const sumPrices = (seats: Pick<Seat, 'price'>[]) =>
  Math.round(seats.reduce((total, seat) => total + seat.price * 100, 0)) / 100;

export type EventSort = 'date' | 'priceAsc' | 'priceDesc' | 'name';

export interface EventFilters {
  query: string;
  type: EventType | 'All';
  venue: string;
  from: string;
  maxPrice: number | null;
  sort: EventSort;
}

const normalize = (text: string) => text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();

const comparers: Record<EventSort, (a: EventItem, b: EventItem) => number> = {
  date: (a, b) => parseApiDate(a.date).getTime() - parseApiDate(b.date).getTime(),
  priceAsc: (a, b) => startingPrice(a) - startingPrice(b),
  priceDesc: (a, b) => startingPrice(b) - startingPrice(a),
  name: (a, b) => a.name.localeCompare(b.name),
};

export function filterEvents(events: EventItem[], filters: EventFilters, now = new Date()): EventItem[] {
  const query = normalize(filters.query.trim());
  const from = filters.from ? new Date(`${filters.from}T00:00:00`) : null;
  return events
    .filter((event) => !isPast(event, now))
    .filter((event) => filters.type === 'All' || event.type === filters.type)
    .filter((event) => !filters.venue || event.venue === filters.venue)
    .filter((event) => !query || normalize(`${event.name} ${event.venue}`).includes(query))
    .filter((event) => !from || parseApiDate(event.date) >= from)
    .filter((event) => filters.maxPrice === null || startingPrice(event) <= filters.maxPrice)
    .sort(comparers[filters.sort]);
}
