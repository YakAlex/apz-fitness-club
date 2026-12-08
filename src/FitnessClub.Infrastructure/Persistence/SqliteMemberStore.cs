using FitnessClub.Application.Membership;
using FitnessClub.Domain.Membership;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence;

// Реалізація IMemberStore через EF Core
public sealed class SqliteMemberStore(FitnessDbContext db) : IMemberStore
{
    public async Task<IReadOnlyList<Member>> List(CancellationToken ct) =>
        await db.Members.Include(m => m.Subscriptions).AsNoTracking().OrderBy(m => m.RegisteredOn).ToListAsync(ct);

    public Task<Member?> Find(Guid id, CancellationToken ct) =>
        db.Members.Include(m => m.Subscriptions).SingleOrDefaultAsync(m => m.Id == id, ct);

    public Task<bool> EmailExists(string email, CancellationToken ct) =>
        db.Members.AnyAsync(m => m.Email == new Email(email), ct);

    public Task Add(Member member, CancellationToken ct)
    {
        db.Members.Add(member);
        return Task.CompletedTask;
    }

    public Task Save(CancellationToken ct) => db.SaveChangesAsync(ct);
}
