using TicketBooking.Adapters.Infrastructure.Payments.Gateways;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Creators;

public sealed class CardGatewayCreator : PaymentGatewayCreator
{
    public override PaymentMethod Method => PaymentMethod.Card;

    protected override IPaymentGateway CreateGateway() => new CardGateway();
}
