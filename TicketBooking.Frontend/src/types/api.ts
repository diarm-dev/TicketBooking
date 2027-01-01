// These types mirror the response and request DTOs of TicketBooking.Adapters.Rest.

export type EventType = 'Concert' | 'Conference' | 'Match';
export type SeatCategory = 'Standard' | 'VIP';
export type SeatState = 'Available' | 'Reserved' | 'Sold';
export type BookingStatus = 'Pending' | 'Paid' | 'Cancelled';
export type PaymentMethod = 'Card' | 'PayPal' | 'Cash';

export interface Seat {
  id: string;
  eventId: string;
  number: number;
  category: SeatCategory;
  price: number;
  state: SeatState;
}

export interface EventItem {
  id: string;
  name: string;
  date: string;
  venue: string;
  type: EventType;
  seats: Seat[];
}

export interface Customer {
  id: string;
  fullName: string;
  email: string;
  phone: string | null;
  isStudent: boolean;
}

export interface BookingItem {
  id: string;
  bookingId: string;
  seatId: string;
  price: number;
}

export interface Ticket {
  id: string;
  bookingId: string;
  seatId: string;
  code: string;
}

export interface Booking {
  id: string;
  eventId: string;
  customerId: string;
  items: BookingItem[];
  tickets: Ticket[];
  subtotal: number;
  discountName: string;
  discountAmount: number;
  totalPrice: number;
  status: BookingStatus;
  paymentMethod: PaymentMethod | null;
  transactionId: string | null;
  refundAmount: number;
  createdAt: string;
  paidAt: string | null;
  cancelledAt: string | null;
}

export interface CreateCustomerRequest {
  fullName: string;
  email: string;
  phone?: string;
  isStudent: boolean;
}

export interface CreateEventRequest {
  name: string;
  date: string;
  venue: string;
  type: EventType;
  seats: { category: SeatCategory; count: number; price: number }[];
}

export interface ReserveBookingRequest {
  customerId: string;
  eventId: string;
  seatIds: string[];
}
