using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using TicketBooking.Domain.Api.Exceptions;

namespace TicketBooking.Adapters.Rest.ExceptionHandling;

// The single place that translates domain exceptions into HTTP status codes.
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string UnexpectedErrorMessage = "an unexpected error occurred";

    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var status = ToStatusCode(exception);
        var isUnexpected = status == StatusCodes.Status500InternalServerError;

        if (isUnexpected)
            _logger.LogError(exception, "Unhandled exception");

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            new { error = isUnexpected ? UnexpectedErrorMessage : exception.Message }, cancellationToken);
        return true;
    }

    private static int ToStatusCode(Exception exception) => exception switch
    {
        ValidationException => StatusCodes.Status400BadRequest,
        NotFoundException => StatusCodes.Status404NotFound,
        ConflictException => StatusCodes.Status409Conflict,
        PaymentFailedException => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    };
}
