using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Adapters.Infrastructure.Payments.Gateways;

public sealed class CashGateway : SimulatedPaymentGateway
{
    public CashGateway() : base(PaymentMethod.Cash, "CASH-") { }
}
