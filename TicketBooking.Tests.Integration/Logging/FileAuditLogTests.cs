using TicketBooking.Adapters.Infrastructure.Logging;

namespace TicketBooking.Tests.Integration.Logging;

[TestFixture]
public class FileAuditLogTests
{
    private string _directory = "";
    private string _filePath = "";

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"tb-audit-{Guid.NewGuid():N}");
        _filePath = Path.Combine(_directory, "audit.log");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public void Write_MissingDirectory_CreatesFileWithTimestampedEntry()
    {
        var log = new FileAuditLog(new FixedTime(), _filePath);

        log.Write("Booking reserved 1");

        Assert.That(File.ReadAllText(_filePath),
            Is.EqualTo("2027-01-01T12:00:00.0000000Z Booking reserved 1" + Environment.NewLine));
    }

    [Test]
    public void Write_ExistingFile_AppendsWithoutOverwriting()
    {
        new FileAuditLog(new FixedTime(), _filePath).Write("first");

        new FileAuditLog(new FixedTime(), _filePath).Write("second");

        var lines = File.ReadAllLines(_filePath);
        Assert.That(lines, Has.Length.EqualTo(2));
        Assert.That(lines[0], Does.EndWith(" first"));
        Assert.That(lines[1], Does.EndWith(" second"));
    }

    [Test]
    public void Write_ConcurrentCalls_KeepsEveryEntryIntact()
    {
        var log = new FileAuditLog(new FixedTime(), _filePath);

        Parallel.For(0, 200, i => log.Write($"entry-{i}"));

        var messages = File.ReadAllLines(_filePath).Select(line => line.Split(' ')[1]);
        Assert.That(messages, Is.EquivalentTo(Enumerable.Range(0, 200).Select(i => $"entry-{i}")));
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    }
}
