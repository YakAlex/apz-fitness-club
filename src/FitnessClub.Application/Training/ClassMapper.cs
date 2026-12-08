using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Перетворення GroupClass на DTO
public sealed class ClassMapper : IClassMapper
{
    public ClassDto ToDto(GroupClass c) => new(
        c.Id, c.Title.Value, c.Coach, c.StartsAt, c.DurationMinutes, c.Capacity, c.FreePlaces,
        c.Bookings.Select(b => b.MemberId).ToArray());
}
