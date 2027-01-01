using System.Reflection;
using TicketBooking.Adapters.Infrastructure.Logging;
using TicketBooking.Adapters.Persistence.Data;
using TicketBooking.Adapters.Rest.Controllers;
using TicketBooking.Domain.Api.Ports;
using TicketBooking.Domain.Services;

namespace TicketBooking.Tests.Integration;

// The dependency rules of the hexagonal architecture, checked on the compiled assemblies.
[TestFixture]
public class ArchitectureTests
{
    private static IEnumerable<string> NonSystemReferences(Type type)
        => type.Assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !name.StartsWith("System") && name != "netstandard");   // coverage tools add netstandard

    [Test]
    public void DomainApi_References_Nothing()
        => Assert.That(NonSystemReferences(typeof(IBookingService)), Is.Empty);

    [Test]
    public void Domain_References_OnlyDomainApi()
        => Assert.That(NonSystemReferences(typeof(BookingService)), Is.EqualTo(new[] { "TicketBooking.Domain.Api" }));

    [TestCase(typeof(BookingsController))]
    [TestCase(typeof(AppDbContext))]
    [TestCase(typeof(FileAuditLog))]
    public void Adapter_InternalReferences_OnlyDomainApi(Type adapterType)
    {
        var internalReferences = NonSystemReferences(adapterType).Where(name => name.StartsWith("TicketBooking"));

        Assert.That(internalReferences, Is.EqualTo(new[] { "TicketBooking.Domain.Api" }));
    }
}
