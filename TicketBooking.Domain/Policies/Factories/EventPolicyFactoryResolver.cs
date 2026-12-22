using TicketBooking.Domain.Api.Model;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Domain.Policies.Factories;

public sealed class EventPolicyFactoryResolver
{
    private readonly Dictionary<EventType, IEventPolicyFactory> _factories;

    public EventPolicyFactoryResolver(IEnumerable<IEventPolicyFactory> factories)
    {
        _factories = factories.ToDictionary(factory => factory.Type);
    }

    public IEventPolicyFactory Resolve(EventType type)
    {
        // V1 used the Match rules for unknown numeric event types.
        return _factories[Enum.IsDefined(type) ? type : EventType.Match];
    }
}
