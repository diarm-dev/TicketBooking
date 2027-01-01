using TicketBooking.Adapters.Infrastructure.External;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Payments.Gateways;

// Adapter: translates IPaymentGateway (decimal amounts, PaymentResult)
// into the PayPal SDK (cents, PayPalResponse).
public sealed class PayPalAdapter : IPaymentGateway
{
    private const string CompletedStatus = "COMPLETED";

    private readonly FakePayPalSdk _sdk = new();

    public PaymentResult Pay(decimal amount, string customerEmail)
    {
        var response = _sdk.MakePayment(ToCents(amount), customerEmail);

        return response.Status == CompletedStatus
            ? new PaymentResult(true, response.PaymentId)
            : new PaymentResult(false, null);
    }

    public void Refund(string transactionId, decimal amount)
    {
        _sdk.Refund(transactionId, ToCents(amount));
    }

    public static long ToCents(decimal amount) => (long)Math.Round(amount * 100);
}
