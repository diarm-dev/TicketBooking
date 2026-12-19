using TicketBooking.Domain.Api.Model;

namespace TicketBooking.Domain.Api.Ports;

public record PaymentResult(bool Success, string? TransactionId);

public interface IPaymentGateway
{
    PaymentResult Pay(decimal amount, string customerEmail);
    void Refund(string transactionId, decimal amount);
}