using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class FakePaymentGateway : IPaymentGateway
{
    public bool ShouldSucceed { get; set; } = true;
    public int PayCalls { get; private set; }
    public int RefundCalls { get; private set; }
    public decimal? LastRefundAmount { get; private set; }

    public PaymentResult Pay(decimal amount, string customerEmail)
    {
        PayCalls++;
        return ShouldSucceed
            ? new PaymentResult(true, "TX-FAKE")
            : new PaymentResult(false, null);
    }

    public void Refund(string transactionId, decimal amount)
    {
        RefundCalls++;
        LastRefundAmount = amount;
    }
}