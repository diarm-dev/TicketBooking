namespace TicketBooking.Bootstrap.Services;

public sealed class AuditLog
{
    private static readonly Lazy<AuditLog> _instance = new(() => new AuditLog());
    public static AuditLog Instance => _instance.Value;

    private readonly object _lock = new();

    private AuditLog() { }

    public void Write(string message)
    {
        lock (_lock)
        {
            File.AppendAllText("audit.log", $"{DateTime.UtcNow:O} {message}{Environment.NewLine}");
        }
    }
}