using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Creators;

// Factory Method: subclasses decide which concrete gateway is created.
public abstract class PaymentGatewayCreator
{
    public abstract PaymentMethod Method { get; }

    public IPaymentGateway Create() => CreateGateway();

    protected abstract IPaymentGateway CreateGateway();
}
