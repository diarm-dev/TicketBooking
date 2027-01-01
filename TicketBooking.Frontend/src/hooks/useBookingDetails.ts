import { seatsById } from '../utils/events';
import { useBooking, useCustomer, useEvent } from './useApi';

/** A booking has only ids, so the event, its seats and the customer are loaded separately. */
export function useBookingDetails(id: string | undefined) {
  const booking = useBooking(id);
  const event = useEvent(booking.data?.eventId);
  const customer = useCustomer(booking.data?.customerId);
  const seatIds = booking.data?.items.map((item) => item.seatId) ?? [];
  return {
    booking: booking.data,
    event: event.data,
    customer: customer.data,
    seats: event.data ? seatsById(event.data, seatIds) : [],
    error: booking.error ?? event.error ?? customer.error,
    retry: () => void Promise.all([booking, event, customer].map((query) => query.error && query.refetch())),
  };
}
