using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Tests.Unit.Fakes;

public class FakeAuditLog : IAuditLog
{
    public List<string> Messages { get; } = new();

    public void Write(string message) => Messages.Add(message);
}