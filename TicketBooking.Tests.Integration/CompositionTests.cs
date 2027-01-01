using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TicketBooking.Adapters.Infrastructure.Logging;
using TicketBooking.Adapters.Infrastructure.Notifications;
using TicketBooking.Adapters.Infrastructure.Payments.Gateways;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Adapters.Persistence.Repositories;
using TicketBooking.Adapters.Rest.Controllers;
using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Services;

namespace TicketBooking.Tests.Integration;

// Checks the real composition root: V2 classes are active, with the right lifetimes and routes.
[TestFixture]
public class CompositionTests
{
    private string _dbPath = "";
    private string? _previousConnection;
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        _previousConnection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        _dbPath = Path.Combine(Path.GetTempPath(), $"tb-composition-{Guid.NewGuid():N}.db");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_dbPath}");
        _factory = new WebApplicationFactory<Program>();
        _ = _factory.Services;
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _factory.Dispose();
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _previousConnection);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }

    [TestCase(typeof(IBookingService), typeof(BookingService))]
    [TestCase(typeof(IEventService), typeof(EventService))]
    [TestCase(typeof(ICustomerService), typeof(CustomerService))]
    [TestCase(typeof(IBookingRepository), typeof(BookingRepository))]
    [TestCase(typeof(IEventRepository), typeof(EventRepository))]
    [TestCase(typeof(ICustomerRepository), typeof(CustomerRepository))]
    [TestCase(typeof(IUnitOfWork), typeof(UnitOfWork))]
    [TestCase(typeof(IAuditLog), typeof(FileAuditLog))]
    [TestCase(typeof(INotificationSender), typeof(ConsoleNotificationSender))]
    public void Resolve_Port_ReturnsV2Implementation(Type port, Type implementation)
    {
        using var scope = _factory.Services.CreateScope();

        var service = scope.ServiceProvider.GetRequiredService(port);

        Assert.That(service, Is.TypeOf(implementation));
    }

    [Test]
    public void Resolve_MultipleRegistrations_ReturnsEveryStrategyAndPolicy()
    {
        var discounts = _factory.Services.GetServices<IDiscountStrategy>().Select(d => d.Name);
        var policies = _factory.Services.GetServices<IEventPolicyFactory>().Select(p => p.Type);

        Assert.That(discounts, Is.EquivalentTo(new[] { "EarlyBird", "Student", "Group", "NoDiscount" }));
        Assert.That(policies, Is.EquivalentTo(Enum.GetValues<EventType>()));
    }

    [TestCase(PaymentMethod.Card, typeof(CardGateway))]
    [TestCase(PaymentMethod.PayPal, typeof(PayPalAdapter))]
    [TestCase(PaymentMethod.Cash, typeof(CashGateway))]
    public void Resolve_PaymentFactory_CreatesGatewayForMethod(PaymentMethod method, Type expected)
    {
        var factory = _factory.Services.GetRequiredService<IPaymentGatewayFactory>();

        Assert.That(factory.Create(method), Is.TypeOf(expected));
    }

    [Test]
    public void Lifetimes_AuditLogIsSingleton_DbContextIsScoped()
    {
        using var first = _factory.Services.CreateScope();
        using var second = _factory.Services.CreateScope();

        var firstDb = first.ServiceProvider.GetRequiredService<AppDbContext>();
        var sameScopeDb = first.ServiceProvider.GetRequiredService<AppDbContext>();
        var otherScopeDb = second.ServiceProvider.GetRequiredService<AppDbContext>();
        var firstLog = first.ServiceProvider.GetRequiredService<IAuditLog>();
        var otherLog = second.ServiceProvider.GetRequiredService<IAuditLog>();

        Assert.That(sameScopeDb, Is.SameAs(firstDb));
        Assert.That(otherScopeDb, Is.Not.SameAs(firstDb));
        Assert.That(otherLog, Is.SameAs(firstLog));
    }

    [Test]
    public void Routes_AllControllers_ComeFromRestAdapterWithoutDuplicates()
    {
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
            .ToList();

        var assemblies = endpoints.Select(e => e.Metadata.GetMetadata<ControllerActionDescriptor>()!
            .ControllerTypeInfo.Assembly).Distinct();
        var routes = endpoints.Select(e =>
            e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single() + " " + e.RoutePattern.RawText).ToList();

        Assert.That(assemblies, Is.EqualTo(new[] { typeof(BookingsController).Assembly }));
        Assert.That(routes, Is.Unique);
        Assert.That(routes, Has.Count.EqualTo(10));
    }
}
