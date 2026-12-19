namespace TicketBooking.Domain.Api.Ports;

public interface IRefundPolicy
{
    // Përqindja e rimbursimit nga 0 në 1, sipas kohës që mbetet deri te eventi.
    decimal RefundRate(TimeSpan timeToEvent);
}