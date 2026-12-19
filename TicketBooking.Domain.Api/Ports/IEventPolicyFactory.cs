using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

// Abstract Factory: çdo lloj eventi ka fabrikën e vet që krijon FAMILJEN e politikave.
public interface IEventPolicyFactory
{
    EventType Type { get; }                 // për cilin lloj eventi është kjo fabrikë
    ISeatLimitPolicy CreateSeatLimitPolicy();
    IRefundPolicy CreateRefundPolicy();
}