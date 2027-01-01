using TicketBooking.Adapters.Infrastructure.Payments.Gateways;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Creators;

public sealed class PayPalGatewayCreator : PaymentGatewayCreator
{
    public override PaymentMethod Method => PaymentMethod.PayPal;

    protected override IPaymentGateway CreateGateway() => new PayPalAdapter();
}
