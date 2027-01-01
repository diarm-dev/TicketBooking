using System.ComponentModel.DataAnnotations;
using TicketBooking.Domain.Api.Commands;

namespace TicketBooking.Adapters.Rest.DTOs.Customers;

public sealed class CreateCustomerRequest
{
    [Required]
    public string FullName { get; set; } = "";
    [Required]
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public bool IsStudent { get; set; }

    public CreateCustomerCommand ToCommand() => new(FullName, Email, Phone, IsStudent);
}
