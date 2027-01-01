using Microsoft.EntityFrameworkCore;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Persistence.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;

    public CustomerRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Customer customer) => await _db.Customers.AddAsync(customer);

    public async Task<Customer?> GetByIdAsync(Guid id)
        => await _db.Customers.FirstOrDefaultAsync(c => c.Id == id);

    public async Task<bool> EmailExistsAsync(string email)
        => await _db.Customers.AnyAsync(c => c.Email == email);
}
