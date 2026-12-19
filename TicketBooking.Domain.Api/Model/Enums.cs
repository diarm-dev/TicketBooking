namespace TicketBooking.Domain.Api.Model;

public enum EventType { Concert, Conference, Match }
public enum SeatCategory { Standard, VIP }
public enum SeatState { Available, Reserved, Sold }
public enum PaymentMethod { Card, PayPal, Cash }
public enum BookingStatus { Pending, Paid, Cancelled }