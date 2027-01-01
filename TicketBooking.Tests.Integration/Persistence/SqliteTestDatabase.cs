using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Adapters.Persistence.Data;

namespace TicketBooking.Tests.Integration.Persistence;

// In-memory SQLite database that lives as long as its connection stays open.
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public SqliteTestDatabase()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    // A new context has an empty change tracker, so reads really come from the database.
    public AppDbContext CreateContext()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
