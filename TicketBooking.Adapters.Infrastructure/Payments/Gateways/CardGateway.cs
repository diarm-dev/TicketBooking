using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Infrastructure.Payments.Gateways;

public sealed class CardGateway : SimulatedPaymentGateway
{
    public CardGateway() : base(PaymentMethod.Card, "CARD-") { }
}
