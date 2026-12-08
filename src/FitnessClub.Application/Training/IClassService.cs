namespace FitnessClub.Application.Training;

// Сценарії контексту Training для контролерів
public interface IClassService
{
    Task<IReadOnlyList<ClassListItemDto>> List(CancellationToken ct = default);
    Task<ClassDetailsDto> Get(Guid id, CancellationToken ct = default);
    Task<ClassDetailsDto> Schedule(ScheduleClassCommand command, CancellationToken ct = default);
    Task<BookingConfirmationDto> Book(Guid classId, BookClassCommand command, CancellationToken ct = default);
    Task<ClassDetailsDto> CancelBooking(Guid classId, Guid memberId, CancellationToken ct = default);
}
