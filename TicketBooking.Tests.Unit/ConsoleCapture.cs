namespace TicketBooking.Tests.Unit;

// Redirects the console while a test reads the simulated output.
public sealed class ConsoleCapture : IDisposable
{
    private readonly TextWriter _original = Console.Out;
    private readonly StringWriter _writer = new();

    public ConsoleCapture() => Console.SetOut(_writer);

    public string Text => _writer.ToString();

    public void Dispose() => Console.SetOut(_original);
}
