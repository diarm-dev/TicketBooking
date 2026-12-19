using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public interface IPaymentGatewayFactory
{
    IPaymentGateway Create(PaymentMethod method);
}