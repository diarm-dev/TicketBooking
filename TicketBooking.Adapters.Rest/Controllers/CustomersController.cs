using Microsoft.AspNetCore.Mvc;
using TicketBooking.Adapters.Rest.DTOs.Customers;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Rest.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerService _customers;

    public CustomersController(ICustomerService customers)
    {
        _customers = customers;
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(CreateCustomerRequest request)
    {
        var customer = await _customers.CreateAsync(request.ToCommand());
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, CustomerResponse.From(customer));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CustomerResponse>> GetById(Guid id)
        => Ok(CustomerResponse.From(await _customers.GetByIdAsync(id)));
}
