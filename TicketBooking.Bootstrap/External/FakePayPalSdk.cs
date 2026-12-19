namespace TicketBooking.Bootstrap.External;

public class PayPalResponse
{
    public String Status { get; set; } = "";
    public String PaymentId { get; set; } = "";
}

public class FakePayPalSdk
{
    public PayPalResponse MakePayment(long amountInCents, string payerEmail)
    {
        if (payerEmail.EndsWith("@fail.test", StringComparison.OrdinalIgnoreCase))
            return new PayPalResponse { Status = "FAILED" };

        return new PayPalResponse { Status = "COMPLETED", PaymentId = "pp- " + Guid.NewGuid().ToString("N")[..8].ToUpper() };
    }

    public PayPalResponse Refund(string paymentId, long amountInCents)
    {
        return new PayPalResponse { Status = "COMPLETED", PaymentId = paymentId };
    }
}