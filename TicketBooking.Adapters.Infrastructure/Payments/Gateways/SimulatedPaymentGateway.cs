using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Gateways;

// Shared behaviour of the payment methods that have no external provider (Card and Cash).
public abstract class SimulatedPaymentGateway : IPaymentGateway
{
    private const string FailingEmailDomain = "@fail.test";

    private readonly PaymentMethod _method;
    private readonly string _transactionPrefix;

    protected SimulatedPaymentGateway(PaymentMethod method, string transactionPrefix)
    {
        _method = method;
        _transactionPrefix = transactionPrefix;
    }

    public PaymentResult Pay(decimal amount, string customerEmail)
    {
        if (customerEmail.EndsWith(FailingEmailDomain, StringComparison.OrdinalIgnoreCase))
            return new PaymentResult(false, null);

        return new PaymentResult(true, _transactionPrefix + Guid.NewGuid().ToString("N")[..8].ToUpper());
    }

    public void Refund(string transactionId, decimal amount)
    {
        Console.WriteLine("[REFUND] " + _method + " " + amount);
    }
}
