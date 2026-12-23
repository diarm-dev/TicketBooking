using TicketBooking.Domain.Api.Commands;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(ICustomerRepository customers, IUnitOfWork unitOfWork)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
    }

    public async Task<Customer> CreateAsync(CreateCustomerCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.FullName) || string.IsNullOrWhiteSpace(command.Email))
            throw new ValidationException("fullName and email are required");

        if (await _customers.EmailExistsAsync(command.Email))
            throw new ConflictException("email already exists");

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            FullName = command.FullName,
            Email = command.Email,
            Phone = command.Phone,
            IsStudent = command.IsStudent
        };

        await _customers.AddAsync(customer);
        await _unitOfWork.SaveChangesAsync();
        return customer;
    }

    public async Task<Customer> GetByIdAsync(Guid id)
    {
        return await _customers.GetByIdAsync(id)
            ?? throw new NotFoundException("customer not found");
    }
}