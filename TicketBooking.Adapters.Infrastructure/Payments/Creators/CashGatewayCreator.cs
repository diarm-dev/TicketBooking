using TicketBooking.Adapters.Infrastructure.Payments.Gateways;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Creators;

public sealed class CashGatewayCreator : PaymentGatewayCreator
{
    public override PaymentMethod Method => PaymentMethod.Cash;

    protected override IPaymentGateway CreateGateway() => new CashGateway();
}
