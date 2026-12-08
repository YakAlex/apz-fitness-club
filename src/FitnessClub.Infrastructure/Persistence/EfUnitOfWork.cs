using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence;

// Unit of Work на EF Core: зберігає всі зміни запиту одним викликом SaveChanges
public sealed class EfUnitOfWork(FitnessDbContext db) : IUnitOfWork
{
    private const int SqliteConstraintViolation = 19;

    public async Task SaveChanges(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Винятки EF і SQLite не виходять за межі Infrastructure
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Дані одночасно змінилися. Оновіть дані та повторіть запит.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintViolation })
        {
            throw new ConflictException("Зміни суперечать уже збереженим даним.");
        }
    }
}
