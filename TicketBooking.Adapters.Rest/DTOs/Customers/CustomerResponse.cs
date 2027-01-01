using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Rest.DTOs.Customers;

public sealed record CustomerResponse(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    bool IsStudent)
{
    public static CustomerResponse From(Customer customer)
        => new(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.IsStudent);
}
