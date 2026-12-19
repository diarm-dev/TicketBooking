using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface ICustomerRepository
{
    Task AddAsync(Customer customer);
    Task<Customer?> GetByIdAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
}