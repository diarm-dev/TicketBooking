import type {
  Booking,
  CreateCustomerRequest,
  CreateEventRequest,
  Customer,
  EventItem,
  PaymentMethod,
  ReserveBookingRequest,
} from '../types/api';
import { request } from './client';

/** Every call the frontend makes. GET /events/{id}/seats is not needed: GET /events/{id} already has every seat with its state. */
export const api = {
  listEvents: () => request<EventItem[]>('/events'),
  getEvent: (id: string) => request<EventItem>(`/events/${id}`),
  createEvent: (body: CreateEventRequest) => request<EventItem>('/events', { method: 'POST', body }),
  getCustomer: (id: string) => request<Customer>(`/customers/${id}`),
  createCustomer: (body: CreateCustomerRequest) => request<Customer>('/customers', { method: 'POST', body }),
  getBooking: (id: string) => request<Booking>(`/bookings/${id}`),
  reserve: (body: ReserveBookingRequest) => request<Booking>('/bookings', { method: 'POST', body }),
  pay: (id: string, method: PaymentMethod) => request<Booking>(`/bookings/${id}/pay`, { method: 'POST', body: { method } }),
  cancel: (id: string) => request<Booking>(`/bookings/${id}/cancel`, { method: 'POST' }),
};
