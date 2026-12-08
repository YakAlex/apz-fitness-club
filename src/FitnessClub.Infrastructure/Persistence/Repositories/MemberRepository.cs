using FitnessClub.Application.Membership;
using FitnessClub.Domain.Membership;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence.Repositories;

public sealed class MemberRepository(FitnessDbContext db) : EfRepository<Member>(db), IMemberRepository
{
    protected override IQueryable<Member> Aggregate => Set.Include(m => m.Subscriptions);

    protected override IQueryable<Member> InListOrder(IQueryable<Member> query) => query.OrderBy(m => m.RegisteredOn);

    public Task<bool> IsEmailTaken(Email email, CancellationToken ct) => Set.AnyAsync(m => m.Email == email, ct);
}
