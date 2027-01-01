using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Discounts;
using TicketBooking.Domain.Policies.Factories;

namespace TicketBooking.Domain.Services;

public class BookingService : IBookingService
{
    private readonly ICustomerRepository _customers;
    private readonly IEventRepository _events;
    private readonly IBookingRepository _bookings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentGatewayFactory _gateways;
    private readonly INotificationSender _notifier;
    private readonly IAuditLog _audit;
    private readonly EventPolicyFactoryResolver _policies;
    private readonly DiscountCalculator _discounts;
    private readonly TimeProvider _time;

    public BookingService(
        ICustomerRepository customers,
        IEventRepository events,
        IBookingRepository bookings,
        IUnitOfWork unitOfWork,
        IPaymentGatewayFactory gateways,
        INotificationSender notifier,
        IAuditLog audit,
        IEnumerable<IEventPolicyFactory> policyFactories,
        IEnumerable<IDiscountStrategy> discounts,
        TimeProvider time)
    {
        _customers = customers;
        _events = events;
        _bookings = bookings;
        _unitOfWork = unitOfWork;
        _gateways = gateways;
        _notifier = notifier;
        _audit = audit;
        _policies = new EventPolicyFactoryResolver(policyFactories);
        _discounts = new DiscountCalculator(discounts);
        _time = time;
    }

    // ===================== RESERVE =====================

    public async Task<Booking> ReserveAsync(Guid customerId, Guid eventId, IReadOnlyList<Guid> seatIds)
    {
        ValidateSeatIds(seatIds);

        var customer = await GetCustomerOrThrowAsync(customerId);
        var ev = await GetEventOrThrowAsync(eventId);

        var now = _time.GetUtcNow().UtcDateTime;
        EnsureEventNotPassed(ev, now);

        var seats = FindSeats(ev, seatIds);
        EnsureWithinSeatLimit(ev, seats.Count);
        EnsureSeatsAvailable(seats);

        var (discountName, rate) = _discounts.ChooseBest(
            new DiscountContext(customer, ev, seats.Count, now));
        var booking = CreateBooking(customer, ev, seats, discountName, rate, now);

        await _bookings.AddAsync(booking);
        await _unitOfWork.SaveChangesAsync();

        _audit.Write("Booking reserved " + booking.Id + " total=" + booking.TotalPrice);
        return booking;
    }

    private static void ValidateSeatIds(IReadOnlyList<Guid>? seatIds)
    {
        if (seatIds == null || seatIds.Count == 0)
            throw new ValidationException("seatIds is required");
        if (seatIds.Distinct().Count() != seatIds.Count)
            throw new ValidationException("duplicate seatIds");
    }

    private static void EnsureEventNotPassed(Event ev, DateTime now)
    {
        if (ev.Date <= now)
            throw new ConflictException("event has already passed");
    }

    private static List<Seat> FindSeats(Event ev, IReadOnlyList<Guid> seatIds)
    {
        var seats = new List<Seat>();
        foreach (var id in seatIds)
        {
            var seat = ev.Seats.FirstOrDefault(s => s.Id == id)
                ?? throw new NotFoundException("seat not found in this event");
            seats.Add(seat);
        }
        return seats;
    }

    private void EnsureWithinSeatLimit(Event ev, int seatCount)
    {
        var max = _policies.Resolve(ev.Type).CreateSeatLimitPolicy().MaxSeats;
        if (seatCount > max)
            throw new ConflictException("too many seats for this event type (max " + max + ")");
    }

    private static void EnsureSeatsAvailable(List<Seat> seats)
    {
        foreach (var seat in seats)
        {
            if (seat.State != SeatState.Available)
                throw new ConflictException("seat " + seat.Number + " is not available");
        }
    }

    private static Booking CreateBooking(Customer customer, Event ev, List<Seat> seats,
        string discountName, decimal rate, DateTime now)
    {
        var subtotal = seats.Sum(s => s.Price);
        var discount = Math.Round(subtotal * rate, 2, MidpointRounding.AwayFromZero);

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            EventId = ev.Id,
            CustomerId = customer.Id,
            Status = BookingStatus.Pending,
            CreatedAt = now,
            Subtotal = subtotal,
            DiscountName = discountName,
            DiscountAmount = discount,
            TotalPrice = subtotal - discount
        };

        foreach (var seat in seats)
        {
            seat.State = SeatState.Reserved;
            booking.Items.Add(new BookingItem
            {
                Id = Guid.NewGuid(),
                BookingId = booking.Id,
                SeatId = seat.Id,
                Price = seat.Price
            });
        }
        return booking;
    }

    // ======================== PAY ========================

    public async Task<Booking> PayAsync(Guid bookingId, PaymentMethod method)
    {
        var booking = await GetBookingOrThrowAsync(bookingId);
        EnsurePending(booking);

        var customer = await GetCustomerOrThrowAsync(booking.CustomerId);
        var payment = Charge(booking, customer, method);

        var ev = await GetEventOrThrowAsync(booking.EventId);
        MarkAsPaid(booking, ev, method, payment.TransactionId, _time.GetUtcNow().UtcDateTime);
        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (ConflictException)
        {
            // Another request paid or cancelled the booking after it was read. Nothing was saved, so give the money back.
            _gateways.Create(method).Refund(payment.TransactionId ?? "", booking.TotalPrice);
            _audit.Write("Payment reversed for booking " + booking.Id);
            throw;
        }

        _notifier.BookingConfirmed(customer, booking);
        _audit.Write("Booking paid " + booking.Id + " via " + method);
        return booking;
    }

    private static void EnsurePending(Booking booking)
    {
        if (booking.Status != BookingStatus.Pending)
            throw new ConflictException("booking is not pending (status: " + booking.Status + ")");
    }

    private PaymentResult Charge(Booking booking, Customer customer, PaymentMethod method)
    {
        var result = _gateways.Create(method).Pay(booking.TotalPrice, customer.Email);
        if (!result.Success)
        {
            _audit.Write("Payment failed for booking " + booking.Id);
            throw new PaymentFailedException("payment failed");
        }
        return result;
    }

    private static void MarkAsPaid(Booking booking, Event ev, PaymentMethod method,
        string? transactionId, DateTime now)
    {
        booking.Status = BookingStatus.Paid;
        booking.PaymentMethod = method;
        booking.TransactionId = transactionId;
        booking.PaidAt = now;

        foreach (var item in booking.Items)
        {
            var seat = ev.Seats.First(s => s.Id == item.SeatId);
            seat.State = SeatState.Sold;

            booking.Tickets.Add(new Ticket
            {
                Id = Guid.NewGuid(),
                BookingId = booking.Id,
                SeatId = item.SeatId,
                Code = "TCK-" + Guid.NewGuid().ToString("N")[..8].ToUpper()
            });
        }
    }

    // ====================== CANCEL ======================

    public async Task<Booking> CancelAsync(Guid bookingId)
    {
        var booking = await GetBookingOrThrowAsync(bookingId);
        EnsureNotCancelled(booking);

        var customer = await GetCustomerOrThrowAsync(booking.CustomerId);
        var ev = await GetEventOrThrowAsync(booking.EventId);
        var now = _time.GetUtcNow().UtcDateTime;

        var wasPaid = booking.Status == BookingStatus.Paid;
        var refund = wasPaid ? CalculateRefund(booking, ev, now) : 0m;

        ReleaseSeats(booking, ev);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = now;
        booking.RefundAmount = refund;
        await _unitOfWork.SaveChangesAsync();

        // Only the request that saved the cancellation gets here, so the money is returned once.
        if (refund > 0)
            _gateways.Create((PaymentMethod)booking.PaymentMethod!).Refund(booking.TransactionId ?? "", refund);

        if (wasPaid)
            _notifier.BookingCancelled(customer, booking);
        _audit.Write("Booking cancelled " + booking.Id + " refund=" + refund);
        return booking;
    }

    private static void EnsureNotCancelled(Booking booking)
    {
        if (booking.Status == BookingStatus.Cancelled)
            throw new ConflictException("booking is already cancelled");
    }

    private decimal CalculateRefund(Booking booking, Event ev, DateTime now)
    {
        var rate = _policies.Resolve(ev.Type).CreateRefundPolicy().RefundRate(ev.Date - now);
        return Math.Round(booking.TotalPrice * rate, 2, MidpointRounding.AwayFromZero);
    }

    private static void ReleaseSeats(Booking booking, Event ev)
    {
        foreach (var item in booking.Items)
        {
            var seat = ev.Seats.First(s => s.Id == item.SeatId);
            seat.State = SeatState.Available;
        }
    }

    // ===================== GET + SHARED =====================

    public Task<Booking> GetByIdAsync(Guid bookingId)
        => GetBookingOrThrowAsync(bookingId);

    private async Task<Booking> GetBookingOrThrowAsync(Guid bookingId)
    {
        return await _bookings.GetByIdAsync(bookingId)
            ?? throw new NotFoundException("booking not found");
    }

    private async Task<Customer> GetCustomerOrThrowAsync(Guid customerId)
    {
        return await _customers.GetByIdAsync(customerId)
            ?? throw new NotFoundException("customer not found");
    }

    private async Task<Event> GetEventOrThrowAsync(Guid eventId)
    {
        return await _events.GetByIdAsync(eventId)
            ?? throw new NotFoundException("event not found");
    }
}