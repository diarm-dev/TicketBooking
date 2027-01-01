using TicketBooking.Adapters.Infrastructure.Payments.Creators;
using TicketBooking.Adapters.Infrastructure.Payments.Factories;
using TicketBooking.Adapters.Infrastructure.Payments.Gateways;
using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Tests.Unit.Payments;

[TestFixture]
public class PaymentGatewayFactoryTests
{
    private static readonly PaymentGatewayFactory Factory = new(
        [new CardGatewayCreator(), new PayPalGatewayCreator(), new CashGatewayCreator()]);

    [TestCase(typeof(CardGatewayCreator), PaymentMethod.Card, typeof(CardGateway))]
    [TestCase(typeof(PayPalGatewayCreator), PaymentMethod.PayPal, typeof(PayPalAdapter))]
    [TestCase(typeof(CashGatewayCreator), PaymentMethod.Cash, typeof(CashGateway))]
    public void Create_ConcreteCreator_ReturnsItsOwnGateway(Type creatorType, PaymentMethod method, Type gatewayType)
    {
        var creator = (PaymentGatewayCreator)Activator.CreateInstance(creatorType)!;

        var gateway = creator.Create();

        Assert.That(creator.Method, Is.EqualTo(method));
        Assert.That(gateway, Is.TypeOf(gatewayType));
    }

    [TestCase(PaymentMethod.Card, typeof(CardGateway))]
    [TestCase(PaymentMethod.PayPal, typeof(PayPalAdapter))]
    [TestCase(PaymentMethod.Cash, typeof(CashGateway))]
    [TestCase((PaymentMethod)99, typeof(CashGateway))]
    public void Create_PaymentMethod_SelectsMatchingGateway(PaymentMethod method, Type expected)
    {
        var gateway = Factory.Create(method);

        Assert.That(gateway, Is.TypeOf(expected));
    }
}
