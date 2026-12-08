namespace FitnessClub.Application.Common.Persistence;

// Unit of Work: зберігає всі зміни операції разом
public interface IUnitOfWork
{
    Task SaveChanges(CancellationToken ct);
}
