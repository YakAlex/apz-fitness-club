namespace FitnessClub.Application.Training;

// Дані заняття для відповіді API
public sealed record ClassDto(
    Guid Id,
    string Title,
    string Coach,
    DateTime StartsAt,
    int DurationMinutes,
    int Capacity,
    int FreePlaces,
    Guid[] MemberIds);
