using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly List<Customer> _items = new();

    public Task AddAsync(Customer customer)
    {
        _items.Add(customer);
        return Task.CompletedTask;
    }

    public Task<Customer?> GetByIdAsync(Guid id)
        => Task.FromResult<Customer?>(_items.FirstOrDefault(c => c.Id == id));

    public Task<bool> EmailExistsAsync(string email)
        => Task.FromResult(_items.Any(c =>
            string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)));
}