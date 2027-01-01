using Microsoft.EntityFrameworkCore;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Adapters.Persistence.Repositories;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Tests.Integration.Persistence;

[TestFixture]
public class UnitOfWorkTests
{
    private SqliteTestDatabase _database = null!;

    [SetUp]
    public void SetUp() => _database = new SqliteTestDatabase();

    [TearDown]
    public void TearDown() => _database.Dispose();

    [Test]
    public async Task AddAsync_WithoutSaveChanges_PersistsNothing()
    {
        await using (var db = _database.CreateContext())
            await new CustomerRepository(db).AddAsync(TestData.Customer());

        await using var check = _database.CreateContext();
        Assert.That(await check.Customers.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task SaveChangesAsync_ThreeRepositoriesOnSharedContext_PersistsEverythingOnce()
    {
        var customer = TestData.Customer();
        var ev = TestData.EventWithSeats();
        await using (var db = _database.CreateContext())
        {
            await new CustomerRepository(db).AddAsync(customer);
            await new EventRepository(db).AddAsync(ev);
            await new BookingRepository(db).AddAsync(TestData.PendingBooking(customer, ev));

            await new UnitOfWork(db).SaveChangesAsync();
        }

        await using var check = _database.CreateContext();
        Assert.That(await check.Customers.CountAsync(), Is.EqualTo(1));
        Assert.That(await check.Seats.CountAsync(), Is.EqualTo(3));
        Assert.That(await check.BookingItems.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task SaveChangesAsync_PaidBooking_PersistsPaymentTicketsAndSeatState()
    {
        var booking = await SavePendingBookingAsync();
        await using (var db = _database.CreateContext())
        {
            var loaded = (await new BookingRepository(db).GetByIdAsync(booking.Id))!;
            var ev = (await new EventRepository(db).GetByIdAsync(booking.EventId))!;
            var seatId = loaded.Items[0].SeatId;
            loaded.Status = BookingStatus.Paid;
            loaded.PaymentMethod = PaymentMethod.PayPal;
            loaded.TransactionId = "pp- 1";
            loaded.PaidAt = TestData.Now;
            loaded.Tickets.Add(new Ticket { Id = Guid.NewGuid(), BookingId = loaded.Id, SeatId = seatId, Code = "TCK-1" });
            ev.Seats.Single(s => s.Id == seatId).State = SeatState.Sold;

            await new UnitOfWork(db).SaveChangesAsync();
        }

        await using var check = _database.CreateContext();
        var saved = (await new BookingRepository(check).GetByIdAsync(booking.Id))!;
        Assert.That(saved.Status, Is.EqualTo(BookingStatus.Paid));
        Assert.That(saved.PaymentMethod, Is.EqualTo(PaymentMethod.PayPal));
        Assert.That(saved.TransactionId, Is.EqualTo("pp- 1"));
        Assert.That(saved.PaidAt, Is.EqualTo(TestData.Now));
        Assert.That(saved.Tickets.Single().Code, Is.EqualTo("TCK-1"));
        Assert.That(await check.Seats.CountAsync(s => s.State == SeatState.Sold), Is.EqualTo(1));
    }

    [Test]
    public async Task SaveChangesAsync_CancelledBooking_PersistsRefundAndStoresStatusAsText()
    {
        var booking = await SavePendingBookingAsync();
        await using (var db = _database.CreateContext())
        {
            var loaded = (await new BookingRepository(db).GetByIdAsync(booking.Id))!;
            loaded.Status = BookingStatus.Cancelled;
            loaded.RefundAmount = 20.01m;
            loaded.CancelledAt = TestData.Now;

            await new UnitOfWork(db).SaveChangesAsync();
        }

        await using var check = _database.CreateContext();
        var saved = (await new BookingRepository(check).GetByIdAsync(booking.Id))!;
        var storedStatus = await check.Database.SqlQueryRaw<string>("SELECT Status AS Value FROM Bookings").SingleAsync();
        Assert.That(saved.RefundAmount, Is.EqualTo(20.01m));
        Assert.That(saved.CancelledAt, Is.EqualTo(TestData.Now));
        Assert.That(storedStatus, Is.EqualTo("Cancelled"));
    }

    [Test]
    public async Task SaveChangesAsync_DuplicateEmail_ThrowsConflictAndRollsBackAllChanges()
    {
        await using (var db = _database.CreateContext())
        {
            await new CustomerRepository(db).AddAsync(TestData.Customer());
            await new UnitOfWork(db).SaveChangesAsync();
        }

        await using (var db = _database.CreateContext())
        {
            await new EventRepository(db).AddAsync(TestData.EventWithSeats());
            await new CustomerRepository(db).AddAsync(TestData.Customer());

            Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(db).SaveChangesAsync());
        }

        await using var check = _database.CreateContext();
        Assert.That(await check.Customers.CountAsync(), Is.EqualTo(1));
        Assert.That(await check.Events.CountAsync(), Is.Zero);
    }

    private async Task<Booking> SavePendingBookingAsync()
    {
        var customer = TestData.Customer();
        var ev = TestData.EventWithSeats();
        var booking = TestData.PendingBooking(customer, ev);
        await using var db = _database.CreateContext();
        db.AddRange(customer, ev, booking);
        await db.SaveChangesAsync();
        return booking;
    }
}
