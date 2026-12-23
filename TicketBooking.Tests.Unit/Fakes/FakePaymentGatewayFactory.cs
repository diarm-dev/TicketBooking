using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class FakePaymentGatewayFactory : IPaymentGatewayFactory
{
    public FakePaymentGateway Gateway { get; } = new();

    public IPaymentGateway Create(PaymentMethod method) => Gateway;
}