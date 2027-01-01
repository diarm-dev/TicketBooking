using TicketBooking.Adapters.Persistence.Repositories;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Tests.Integration.Persistence;

[TestFixture]
public class RepositoryTests
{
    private SqliteTestDatabase _database = null!;

    [SetUp]
    public void SetUp() => _database = new SqliteTestDatabase();

    [TearDown]
    public void TearDown() => _database.Dispose();

    private async Task SaveAsync(params object[] entities)
    {
        await using var db = _database.CreateContext();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    [Test]
    public async Task GetByIdAsync_SavedEvent_ReturnsEventWithSeats()
    {
        var ev = TestData.EventWithSeats();
        await SaveAsync(ev);
        await using var db = _database.CreateContext();

        var loaded = await new EventRepository(db).GetByIdAsync(ev.Id);

        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.Name, Is.EqualTo("Test event"));
        Assert.That(loaded.Type, Is.EqualTo(EventType.Conference));
        Assert.That(loaded.Date, Is.EqualTo(ev.Date));
        Assert.That(loaded.Seats, Has.Count.EqualTo(3));
        Assert.That(loaded.Seats.All(s => s.Price == 49.99m && s.Category == SeatCategory.VIP), Is.True);
    }

    [Test]
    public async Task GetByIdAsync_MissingIds_ReturnNull()
    {
        await using var db = _database.CreateContext();

        Assert.That(await new EventRepository(db).GetByIdAsync(Guid.NewGuid()), Is.Null);
        Assert.That(await new CustomerRepository(db).GetByIdAsync(Guid.NewGuid()), Is.Null);
        Assert.That(await new BookingRepository(db).GetByIdAsync(Guid.NewGuid()), Is.Null);
    }

    [Test]
    public async Task GetAllAsync_TwoEvents_ReturnsBothWithSeats()
    {
        await SaveAsync(TestData.EventWithSeats(1), TestData.EventWithSeats(2));
        await using var db = _database.CreateContext();

        var events = await new EventRepository(db).GetAllAsync();

        Assert.That(events.Select(e => e.Seats.Count), Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public async Task ExistsAsync_SavedAndMissingEvent_ReturnsTrueAndFalse()
    {
        var ev = TestData.EventWithSeats();
        await SaveAsync(ev);
        await using var db = _database.CreateContext();
        var events = new EventRepository(db);

        Assert.That(await events.ExistsAsync(ev.Id), Is.True);
        Assert.That(await events.ExistsAsync(Guid.NewGuid()), Is.False);
    }

    [Test]
    public async Task GetAvailableSeatsAsync_MixedStates_ReturnsOnlyAvailableSeatsOfEvent()
    {
        var ev = TestData.EventWithSeats();
        ev.Seats[0].State = SeatState.Reserved;
        ev.Seats[1].State = SeatState.Sold;
        await SaveAsync(ev, TestData.EventWithSeats());
        await using var db = _database.CreateContext();

        var seats = await new EventRepository(db).GetAvailableSeatsAsync(ev.Id);

        Assert.That(seats.Select(s => s.Id), Is.EqualTo(new[] { ev.Seats[2].Id }));
    }

    [Test]
    public async Task GetSeatsByIdsAsync_SelectedIds_ReturnsThoseSeats()
    {
        var ev = TestData.EventWithSeats();
        await SaveAsync(ev);
        await using var db = _database.CreateContext();
        var ids = ev.Seats.Take(2).Select(s => s.Id).ToList();

        var seats = await new EventRepository(db).GetSeatsByIdsAsync(ids);

        Assert.That(seats.Select(s => s.Id), Is.EquivalentTo(ids));
    }

    [Test]
    public async Task GetByIdAsync_SavedCustomer_ReturnsAllFields()
    {
        var customer = TestData.Customer();
        await SaveAsync(customer);
        await using var db = _database.CreateContext();

        var loaded = await new CustomerRepository(db).GetByIdAsync(customer.Id);

        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.FullName, Is.EqualTo("Era Test"));
        Assert.That(loaded.Email, Is.EqualTo("era@test.com"));
        Assert.That(loaded.Phone, Is.EqualTo("044111222"));
        Assert.That(loaded.IsStudent, Is.True);
    }

    [TestCase("era@test.com", true)]
    [TestCase("other@test.com", false)]
    [TestCase("ERA@test.com", false)] // V1 compares emails case-sensitively
    public async Task EmailExistsAsync_GivenEmail_MatchesV1Comparison(string email, bool expected)
    {
        await SaveAsync(TestData.Customer());
        await using var db = _database.CreateContext();

        var exists = await new CustomerRepository(db).EmailExistsAsync(email);

        Assert.That(exists, Is.EqualTo(expected));
    }

    [Test]
    public async Task GetByIdAsync_SavedBooking_ReturnsItemsAndExactAmounts()
    {
        var customer = TestData.Customer();
        var ev = TestData.EventWithSeats();
        var booking = TestData.PendingBooking(customer, ev);
        await SaveAsync(customer, ev, booking);
        await using var db = _database.CreateContext();

        var loaded = await new BookingRepository(db).GetByIdAsync(booking.Id);

        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.Status, Is.EqualTo(BookingStatus.Pending));
        Assert.That(loaded.TotalPrice, Is.EqualTo(39.99m));
        Assert.That(loaded.DiscountAmount, Is.EqualTo(10.00m));
        Assert.That(loaded.PaymentMethod, Is.Null);
        Assert.That(loaded.Items.Single().SeatId, Is.EqualTo(ev.Seats[0].Id));
        Assert.That(loaded.Tickets, Is.Empty);
    }
}
