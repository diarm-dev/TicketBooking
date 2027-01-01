import { render } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { vi } from 'vitest';
import { App } from '../App';
import type { Booking, Customer, EventItem, EventType, Seat } from '../types/api';

// Component tests replace only the network. The application code, routing and session are the real ones.
// The end-to-end tests in /e2e run against the real backend.

export const daysFromNow = (days: number) => new Date(Date.now() + days * 86_400_000).toISOString();

export function makeEvent(id: string, overrides: Partial<Omit<EventItem, 'seats'>> = {}, seats?: Partial<Seat>[]): EventItem {
  const list = seats ?? [...Array.from({ length: 8 }, () => ({})), { category: 'VIP' as const, price: 60 }, { category: 'VIP' as const, price: 60 }];
  return {
    id,
    name: `Event ${id}`,
    date: daysFromNow(20),
    venue: 'Prishtina',
    type: 'Concert' as EventType,
    ...overrides,
    seats: list.map((seat, index) => ({ id: `${id}-s${index + 1}`, eventId: id, number: index + 1, category: 'Standard', price: 30, state: 'Available', ...seat })),
  };
}

export const customer: Customer = { id: 'c1', fullName: 'Arta Krasniqi', email: 'arta@example.com', phone: null, isStudent: true };

export function makeBooking(event: EventItem, seatIds: string[], overrides: Partial<Booking> = {}): Booking {
  return {
    id: 'b1000000-0000',
    eventId: event.id,
    customerId: customer.id,
    items: seatIds.map((seatId) => ({ id: `i-${seatId}`, bookingId: 'b1000000-0000', seatId, price: 30 })),
    tickets: [],
    subtotal: 60,
    discountName: 'Student',
    discountAmount: 12,
    totalPrice: 48,
    status: 'Pending',
    paymentMethod: null,
    transactionId: null,
    refundAmount: 0,
    createdAt: '2027-01-01T10:00:00',
    paidAt: null,
    cancelledAt: null,
    ...overrides,
  };
}

type Reply = { status?: number; body: unknown } | Promise<{ status?: number; body: unknown }>;
type Handler = (body: unknown) => Reply;

/** Keys look like "GET /events". Unknown calls fail the test instead of being answered silently. */
export function stubBackend(routes: Record<string, Handler>) {
  const calls: { key: string; body: unknown }[] = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const key = `${init?.method ?? 'GET'} ${url.replace('/api', '')}`;
    const body: unknown = init?.body ? JSON.parse(init.body as string) : undefined;
    calls.push({ key, body });
    const handler = routes[key];
    if (!handler) throw new Error(`Unexpected call: ${key}`);
    const reply = await handler(body);
    return new Response(JSON.stringify(reply.body), { status: reply.status ?? 200 });
  });
  return { calls, count: (key: string) => calls.filter((call) => call.key === key).length };
}

export function renderApp(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}
