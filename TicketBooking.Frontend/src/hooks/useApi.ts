import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useRef } from 'react';
import { ApiError } from '../api/client';
import { api } from '../api/ticketBookingApi';
import { session, useSession } from '../services/session';
import type { Booking, EventItem, PaymentMethod } from '../types/api';

const SEAT_REFRESH_MS = 10_000;

export const useEvents = () => useQuery({ queryKey: ['events'], queryFn: api.listEvents });

export const useEvent = (id: string | undefined, { live = false } = {}) =>
  useQuery({
    queryKey: ['event', id],
    queryFn: () => api.getEvent(id!),
    enabled: !!id,
    refetchInterval: live ? SEAT_REFRESH_MS : false,
  });

export const useBooking = (id: string | undefined) =>
  useQuery({ queryKey: ['booking', id], queryFn: () => api.getBooking(id!), enabled: !!id });

export const useCustomer = (id: string | null | undefined) =>
  useQuery({ queryKey: ['customer', id], queryFn: () => api.getCustomer(id!), enabled: !!id, staleTime: Infinity });

export function useActiveCustomer() {
  const { activeCustomerId } = useSession();
  const query = useCustomer(activeCustomerId);
  const missing = query.error instanceof ApiError && query.error.status === 404;
  useEffect(() => {
    if (missing && activeCustomerId) session.forgetCustomer(activeCustomerId);
  }, [missing, activeCustomerId]);
  return query;
}

/** Bookings that the active customer made in this browser. The API has no endpoint that lists them. */
export function useSessionBookings() {
  const { bookings, activeCustomerId } = useSession();
  const ids = bookings.filter((booking) => booking.customerId === activeCustomerId).map((booking) => booking.id);
  const results = useQueries({ queries: ids.map((id) => ({ queryKey: ['booking', id], queryFn: () => api.getBooking(id) })) });
  return { ids, results };
}

/** Ignores calls while the previous one is still running, even two clicks inside the same frame. */
function useSingleFlight<A extends unknown[], R>(action: (...args: A) => Promise<R>) {
  const running = useRef(false);
  return useCallback(
    async (...args: A): Promise<R | undefined> => {
      if (running.current) return undefined;
      running.current = true;
      try {
        return await action(...args);
      } finally {
        running.current = false;
      }
    },
    [action],
  );
}

function useRefreshSeats() {
  const client = useQueryClient();
  return useCallback(
    (eventId: string) => {
      void client.invalidateQueries({ queryKey: ['events'] });
      return client.invalidateQueries({ queryKey: ['event', eventId] });
    },
    [client],
  );
}

// Mutations are never retried automatically: a repeated payment or cancellation could run twice.

export function useRegisterCustomer() {
  const client = useQueryClient();
  const mutation = useMutation({
    mutationFn: api.createCustomer,
    onSuccess: (customer) => {
      client.setQueryData(['customer', customer.id], customer);
      session.addCustomer(customer.id);
    },
  });
  return { ...mutation, submit: useSingleFlight(mutation.mutateAsync) };
}

export function useCreateEvent() {
  const client = useQueryClient();
  const mutation = useMutation({
    mutationFn: api.createEvent,
    onSuccess: (event: EventItem) => {
      client.setQueryData(['event', event.id], event);
      return client.invalidateQueries({ queryKey: ['events'] });
    },
  });
  return { ...mutation, submit: useSingleFlight(mutation.mutateAsync) };
}

export function useReserve() {
  const client = useQueryClient();
  const refreshSeats = useRefreshSeats();
  const mutation = useMutation({
    mutationFn: api.reserve,
    onSuccess: (booking) => {
      client.setQueryData(['booking', booking.id], booking);
      session.addBooking(booking.id, booking.customerId);
    },
    onSettled: (_booking, _error, request) => refreshSeats(request.eventId),
  });
  return { ...mutation, submit: useSingleFlight(mutation.mutateAsync) };
}

function useBookingChange<V>(booking: Booking | undefined, change: (id: string, variable: V) => Promise<Booking>) {
  const client = useQueryClient();
  const refreshSeats = useRefreshSeats();
  const mutation = useMutation({
    mutationFn: (variable: V) => change(booking!.id, variable),
    onSuccess: (changed) => client.setQueryData(['booking', changed.id], changed),
    onError: () => client.invalidateQueries({ queryKey: ['booking', booking!.id] }),
    onSettled: () => refreshSeats(booking!.eventId),
  });
  return { ...mutation, submit: useSingleFlight(mutation.mutateAsync) };
}

export const usePayBooking = (booking: Booking | undefined) =>
  useBookingChange<PaymentMethod>(booking, (id, method) => api.pay(id, method));

export const useCancelBooking = (booking: Booking | undefined) => useBookingChange<void>(booking, (id) => api.cancel(id));
