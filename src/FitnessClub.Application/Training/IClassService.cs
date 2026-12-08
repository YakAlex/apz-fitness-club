namespace FitnessClub.Application.Training;

// Сценарії контексту Training для контролерів
public interface IClassService
{
    Task<IReadOnlyList<ClassDto>> List(CancellationToken ct = default);
    Task<ClassDto> Get(Guid id, CancellationToken ct = default);
    Task<ClassDto> Schedule(string? title, string? coach, DateTime startsAt, int durationMinutes, int capacity,
        CancellationToken ct = default);
    Task<ClassDto> Book(Guid classId, Guid memberId, CancellationToken ct = default);
    Task<ClassDto> CancelBooking(Guid classId, Guid memberId, CancellationToken ct = default);
}
