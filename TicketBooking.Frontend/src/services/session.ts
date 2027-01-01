import { useSyncExternalStore } from 'react';

// Only ids are kept in the browser. Names, emails and prices always come from the API.
export interface Session {
  customerIds: string[];
  activeCustomerId: string | null;
  bookings: { id: string; customerId: string }[];
  draft: { eventId: string; seatIds: string[] } | null;
}

const STORAGE_KEY = 'ticketbooking.session';
const EMPTY: Session = { customerIds: [], activeCustomerId: null, bookings: [], draft: null };

function load(): Session {
  try {
    return { ...EMPTY, ...(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}') as Partial<Session>) };
  } catch {
    return EMPTY;
  }
}

let current = load();
const listeners = new Set<() => void>();

function update(change: Partial<Session>) {
  current = { ...current, ...change };
  localStorage.setItem(STORAGE_KEY, JSON.stringify(current));
  listeners.forEach((listener) => listener());
}

// Another tab changed the session.
window.addEventListener('storage', (event) => {
  if (event.key !== STORAGE_KEY) return;
  current = load();
  listeners.forEach((listener) => listener());
});

export const session = {
  get: () => current,
  subscribe(listener: () => void) {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },
  addCustomer: (id: string) =>
    update({ customerIds: [...current.customerIds.filter((known) => known !== id), id], activeCustomerId: id }),
  selectCustomer: (id: string) => update({ activeCustomerId: id }),
  /** Used when the API no longer knows a customer, for example after the demo database was replaced. */
  forgetCustomer(id: string) {
    const customerIds = current.customerIds.filter((known) => known !== id);
    update({
      customerIds,
      activeCustomerId: current.activeCustomerId === id ? (customerIds.at(-1) ?? null) : current.activeCustomerId,
      bookings: current.bookings.filter((booking) => booking.customerId !== id),
    });
  },
  addBooking: (id: string, customerId: string) => update({ bookings: [{ id, customerId }, ...current.bookings] }),
  setDraft: (draft: Session['draft']) => update({ draft }),
  clear: () => update(EMPTY),
};

export const useSession = () => useSyncExternalStore(session.subscribe, session.get);
