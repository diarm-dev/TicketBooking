using Microsoft.EntityFrameworkCore;
using TicketBooking.Bootstrap.Data;
using TicketBooking.Bootstrap.External;
using TicketBooking.Bootstrap.Models;

namespace TicketBooking.Bootstrap.Services;

// v1: GOD CLASS, i çrregullt me qëllim, por i SAKTË (zbaton të gjitha rregullat e biznesit).
public class BookingService
{
    private readonly AppDbContext _db;

    public BookingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult> Reserve(Guid customerId, Guid eventId, List<Guid>? seatIds)
    {
        if (seatIds == null || seatIds.Count == 0)
            return ServiceResult.Fail(400, "seatIds is required");
        if (seatIds.Distinct().Count() != seatIds.Count)
            return ServiceResult.Fail(400, "duplicate seatIds");

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null)
            return ServiceResult.Fail(404, "customer not found");

        var ev = await _db.Events.Include(e => e.Seats).FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null)
            return ServiceResult.Fail(404, "event not found");

        var now = DateTime.UtcNow;
        if (ev.Date <= now)
            return ServiceResult.Fail(409, "event has already passed");

        var seats = new List<Seat>();
        foreach (var id in seatIds)
        {
            var seat = ev.Seats.FirstOrDefault(s => s.Id == id);
            if (seat == null)
                return ServiceResult.Fail(404, "seat not found in this event");
            seats.Add(seat);
        }

        // Limiti i vendeve sipas llojit të eventit (switch #1)
        int max;
        switch (ev.Type)
        {
            case EventType.Concert: max = 6; break;
            case EventType.Conference: max = 10; break;
            case EventType.Match: max = 4; break;
            default: max = 4; break;
        }
        if (seats.Count > max)
            return ServiceResult.Fail(409, "too many seats for this event type (max " + max + ")");

        foreach (var seat in seats)
        {
            if (seat.State != SeatState.Available)
                return ServiceResult.Fail(409, "seat " + seat.Number + " is not available");
        }

        decimal subtotal = 0;
        foreach (var seat in seats)
            subtotal += seat.Price;

        // Zbritjet: zbatohet vetëm më e madhja (numra magjikë: 0.15, 0.20, 0.10, 30, 5)
        decimal rate = 0m;
        string discountName = "NoDiscount";
        var timeToEvent = ev.Date - now;
        if (timeToEvent >= TimeSpan.FromDays(30))
        {
            rate = 0.15m;
            discountName = "EarlyBird";
        }
        if (customer.IsStudent)
        {
            if (0.20m > rate)
            {
                rate = 0.20m;
                discountName = "Student";
            }
        }
        if (seats.Count >= 5)
        {
            if (0.10m > rate)
            {
                rate = 0.10m;
                discountName = "Group";
            }
        }

        // Booking mbushet fushë pas fushe (pa Builder)
        var booking = new Booking();
        booking.Id = Guid.NewGuid();
        booking.EventId = ev.Id;
        booking.CustomerId = customer.Id;
        booking.Status = "Pending";
        booking.CreatedAt = now;
        booking.Subtotal = subtotal;
        booking.DiscountName = discountName;
        booking.DiscountAmount = Math.Round(subtotal * rate, 2, MidpointRounding.AwayFromZero);
        booking.TotalPrice = subtotal - booking.DiscountAmount;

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

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        AuditLog.Instance.Write("Booking reserved " + booking.Id + " total=" + booking.TotalPrice);
        return ServiceResult.Created(booking);
    }

    public async Task<ServiceResult> Pay(Guid bookingId, PaymentMethod method)
    {
        var booking = await _db.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking == null)
            return ServiceResult.Fail(404, "booking not found");

        if (booking.Status != "Pending")
            return ServiceResult.Fail(409, "booking is not pending (status: " + booking.Status + ")");

        var customer = await _db.Customers.FirstAsync(c => c.Id == booking.CustomerId);
        bool failed = customer.Email.EndsWith("@fail.test", StringComparison.OrdinalIgnoreCase);

        // Pagesa: logjika e ofruesve brenda logjikës së biznesit (Factory Method mungon)
        string? transactionId;
        bool ok;
        if (method == PaymentMethod.Card)
        {
            ok = !failed;
            transactionId = ok ? "CARD-" + Guid.NewGuid().ToString("N")[..8].ToUpper() : null;
        }
        else if (method == PaymentMethod.PayPal)
        {
            var sdk = new FakePayPalSdk();
            long cents = (long)Math.Round(booking.TotalPrice * 100);
            var response = sdk.MakePayment(cents, customer.Email);
            ok = response.Status == "COMPLETED";
            transactionId = ok ? response.PaymentId : null;
        }
        else
        {
            ok = !failed;
            transactionId = ok ? "CASH-" + Guid.NewGuid().ToString("N")[..8].ToUpper() : null;
        }

        if (!ok)
        {
            AuditLog.Instance.Write("Payment failed for booking " + booking.Id);
            return ServiceResult.Fail(422, "payment failed");
        }

        booking.Status = "Paid";
        booking.PaymentMethod = method;
        booking.TransactionId = transactionId;
        booking.PaidAt = DateTime.UtcNow;

        var seatIds = booking.Items.Select(i => i.SeatId).ToList();
        var seats = await _db.Seats.Where(s => seatIds.Contains(s.Id)).ToListAsync();
        foreach (var seat in seats)
            seat.State = SeatState.Sold;

        foreach (var item in booking.Items)
        {
            booking.Tickets.Add(new Ticket
            {
                Id = Guid.NewGuid(),
                BookingId = booking.Id,
                SeatId = item.SeatId,
                Code = "TCK-" + Guid.NewGuid().ToString("N")[..8].ToUpper()
            });
        }

        await _db.SaveChangesAsync();

        // Njoftimi: Console.WriteLine brenda logjikës (concrete dependency)
        Console.WriteLine("[EMAIL] to " + customer.Email + ": booking " + booking.Id + " confirmed, total " + booking.TotalPrice);
        AuditLog.Instance.Write("Booking paid " + booking.Id + " via " + method);
        return ServiceResult.Ok(booking);
    }

    public async Task<ServiceResult> Cancel(Guid bookingId)
    {
        var booking = await _db.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking == null)
            return ServiceResult.Fail(404, "booking not found");

        if (booking.Status == "Cancelled")
            return ServiceResult.Fail(409, "booking is already cancelled");

        var customer = await _db.Customers.FirstAsync(c => c.Id == booking.CustomerId);
        decimal refund = 0m;

        if (booking.Status == "Paid")
        {
            var ev = await _db.Events.FirstAsync(e => e.Id == booking.EventId);
            var timeToEvent = ev.Date - DateTime.UtcNow;

            // Rimbursimi sipas llojit të eventit (switch #2, kopje e logjikës së limitit)
            decimal pct = 0m;
            switch (ev.Type)
            {
                case EventType.Concert:
                    if (timeToEvent > TimeSpan.FromDays(7)) pct = 1m;
                    else if (timeToEvent >= TimeSpan.FromDays(2)) pct = 0.5m;
                    else pct = 0m;
                    break;
                case EventType.Conference:
                    if (timeToEvent >= TimeSpan.FromDays(2)) pct = 1m;
                    else pct = 0m;
                    break;
                case EventType.Match:
                    pct = 0m;
                    break;
            }

            refund = Math.Round(booking.TotalPrice * pct, 2, MidpointRounding.AwayFromZero);

            if (refund > 0)
            {
                if (booking.PaymentMethod == PaymentMethod.PayPal)
                {
                    var sdk = new FakePayPalSdk();
                    sdk.Refund(booking.TransactionId ?? "", (long)Math.Round(refund * 100));
                }
                else
                {
                    Console.WriteLine("[REFUND] " + booking.PaymentMethod + " " + refund);
                }
            }
        }

        // Vendet lirohen (si për Pending ashtu edhe për Paid)
        var seatIds = booking.Items.Select(i => i.SeatId).ToList();
        var seats = await _db.Seats.Where(s => seatIds.Contains(s.Id)).ToListAsync();
        foreach (var seat in seats)
            seat.State = SeatState.Available;

        bool wasPaid = booking.Status == "Paid";
        booking.Status = "Cancelled";
        booking.CancelledAt = DateTime.UtcNow;
        booking.RefundAmount = refund;

        await _db.SaveChangesAsync();

        if (wasPaid)
            Console.WriteLine("[EMAIL] to " + customer.Email + ": booking " + booking.Id + " cancelled, refund " + refund);
        AuditLog.Instance.Write("Booking cancelled " + booking.Id + " refund=" + refund);
        return ServiceResult.Ok(booking);
    }
}