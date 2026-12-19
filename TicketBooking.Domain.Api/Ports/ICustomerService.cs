using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface ICustomerService
{
    Task<Customer> CreateAsync(CreateCustomerCommand command);
    Task<Customer> GetByIdAsync(Guid id);
}