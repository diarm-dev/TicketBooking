using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Domain.Api.Exceptions;
using TicketBooking.Domain.Api.Ports;

namespace TicketBooking.Adapters.Persistence.Data;

// Commits every change tracked by the shared DbContext in one transaction.
public sealed class UnitOfWork : IUnitOfWork
{
    private const int SqliteUniqueConstraintViolation = 2067;

    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
    }

    public async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("the data was changed by another request, try again");
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException("a record with the same unique value already exists");
        }
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraintViolation };
}
