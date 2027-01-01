using TicketBooking.Adapters.Infrastructure.Payments.Creators;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Factories;

// Only selects the creator; the creator's factory method builds the gateway.
public sealed class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly Dictionary<PaymentMethod, PaymentGatewayCreator> _creators;

    public PaymentGatewayFactory(IEnumerable<PaymentGatewayCreator> creators)
    {
        _creators = creators.ToDictionary(creator => creator.Method);
    }

    public IPaymentGateway Create(PaymentMethod method)
    {
        // V1 handled unknown numeric payment methods as Cash.
        return _creators[Enum.IsDefined(method) ? method : PaymentMethod.Cash].Create();
    }
}
