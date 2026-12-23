using NUnit.Framework;
using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Services;
using TicketBooking.Tests.Unit.Fakes;

namespace TicketBooking.Tests.Unit;

[TestFixture]
public class EventAndCustomerServiceTests
{
    private InMemoryCustomerRepository _customers = null!;
    private InMemoryEventRepository _events = null!;
    private FakeUnitOfWork _unitOfWork = null!;
    private CustomerService _customerService = null!;
    private EventService _eventService = null!;

    [SetUp]
    public void SetUp()
    {
        _customers = new InMemoryCustomerRepository();
        _events = new InMemoryEventRepository();
        _unitOfWork = new FakeUnitOfWork();
        _customerService = new CustomerService(_customers, _unitOfWork);
        _eventService = new EventService(_events, _unitOfWork);
    }

    [Test]
    public async Task CreateCustomerAsync_ValidCommand_SavesCustomer()
    {
        var command = new CreateCustomerCommand("Era Test", "era@test.com", null, true);

        var customer = await _customerService.CreateAsync(command);

        Assert.That(customer.IsStudent, Is.True);
        Assert.That(await _customers.EmailExistsAsync("era@test.com"), Is.True);
        Assert.That(_unitOfWork.SaveCount, Is.EqualTo(1));
    }

    [Test]
    public async Task CreateCustomerAsync_DuplicateEmail_ThrowsConflict()
    {
        var command = new CreateCustomerCommand("Era Test", "era@test.com", null, false);
        await _customerService.CreateAsync(command);

        Assert.ThrowsAsync<ConflictException>(() => _customerService.CreateAsync(command));
    }

    [Test]
    public async Task CreateEventAsync_TwoSeatGroups_CreatesNumberedAvailableSeats()
    {
        var command = new CreateEventCommand(
            "Koncerti", DateTime.UtcNow.AddDays(30), "Arena", EventType.Concert,
            new List<SeatGroupCommand>
            {
                new(SeatCategory.Standard, 3, 50m),
                new(SeatCategory.Standard, 2, 80m)
            });

        var ev = await _eventService.CreateAsync(command);

        Assert.That(ev.Seats.Count, Is.EqualTo(5));
        Assert.That(ev.Seats.Select(s => s.Number), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        Assert.That(ev.Seats.All(s => s.State == SeatState.Available), Is.True);
        Assert.That(_unitOfWork.SaveCount, Is.EqualTo(1));
    }

    [Test]
    public void GetEventByIdAsync_UnknownId_ThrowsNotFound()
    {
        Assert.ThrowsAsync<NotFoundException>(() => _eventService.GetByIdAsync(Guid.NewGuid()));
    }
}