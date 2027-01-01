using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Infrastructure.Logging;

// Register as a singleton: the lock protects the file only within one instance.
public sealed class FileAuditLog : IAuditLog
{
    private readonly object _lock = new();
    private readonly TimeProvider _time;
    private readonly string _filePath;

    public FileAuditLog(TimeProvider time, string filePath = "audit.log")
    {
        _time = time;
        _filePath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
    }

    public void Write(string message)
    {
        var entry = $"{_time.GetUtcNow().UtcDateTime:O} {message}{Environment.NewLine}";

        lock (_lock)
        {
            File.AppendAllText(_filePath, entry);
        }
    }
}
