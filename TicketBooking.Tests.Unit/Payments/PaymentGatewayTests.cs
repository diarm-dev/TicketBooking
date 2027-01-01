using TicketBooking.Adapters.Infrastructure.Payments.Gateways;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Payments;

[TestFixture]
[NonParallelizable]
public class PaymentGatewayTests
{
    private static IEnumerable<TestCaseData> Gateways()
    {
        yield return new TestCaseData(new CardGateway(), "^CARD-[0-9A-F]{8}$").SetArgDisplayNames("Card");
        yield return new TestCaseData(new CashGateway(), "^CASH-[0-9A-F]{8}$").SetArgDisplayNames("Cash");
        yield return new TestCaseData(new PayPalAdapter(), "^pp- [0-9A-F]{8}$").SetArgDisplayNames("PayPal");
    }

    [TestCaseSource(nameof(Gateways))]
    public void Pay_ValidCustomer_ReturnsSuccessWithTransactionId(IPaymentGateway gateway, string idPattern)
    {
        var result = gateway.Pay(50m, "era@test.com");

        Assert.That(result.Success, Is.True);
        Assert.That(result.TransactionId, Does.Match(idPattern));
    }

    [TestCaseSource(nameof(Gateways))]
    public void Pay_FailTestEmail_ReturnsFailureWithoutTransactionId(IPaymentGateway gateway, string idPattern)
    {
        var result = gateway.Pay(50m, "era@FAIL.test");

        Assert.That(result, Is.EqualTo(new PaymentResult(false, null)));
    }

    [Test]
    public void Refund_Card_WritesSimulatedRefund()
    {
        using var console = new ConsoleCapture();

        new CardGateway().Refund("CARD-1", 80m);

        Assert.That(console.Text, Is.EqualTo("[REFUND] Card 80" + Environment.NewLine));
    }

    [Test]
    public void Refund_Cash_WritesSimulatedRefund()
    {
        using var console = new ConsoleCapture();

        new CashGateway().Refund("CASH-1", 80m);

        Assert.That(console.Text, Is.EqualTo("[REFUND] Cash 80" + Environment.NewLine));
    }

    [Test]
    public void Refund_PayPal_DelegatesToSdkWithoutConsoleOutput()
    {
        using var console = new ConsoleCapture();
        var adapter = new PayPalAdapter();

        Assert.That(() => adapter.Refund("pp- 1", 80m), Throws.Nothing);
        Assert.That(console.Text, Is.Empty);
    }

    [TestCase("12.34", 1234)]
    [TestCase("0.01", 1)]
    [TestCase("0", 0)]
    [TestCase("100", 10000)]
    [TestCase("19.99", 1999)]
    public void ToCents_EuroAmount_ReturnsCents(string amount, long expected)
    {
        var cents = PayPalAdapter.ToCents(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));

        Assert.That(cents, Is.EqualTo(expected));
    }
}
