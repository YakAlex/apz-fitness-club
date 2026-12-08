using FitnessClub.Application.Training;
using FitnessClub.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence.Repositories;

public sealed class GroupClassRepository(FitnessDbContext db) : EfRepository<GroupClass>(db), IGroupClassRepository
{
    protected override IQueryable<GroupClass> Aggregate => Set.Include(c => c.Bookings);

    protected override IQueryable<GroupClass> InListOrder(IQueryable<GroupClass> query) => query.OrderBy(c => c.StartsAt);
}
