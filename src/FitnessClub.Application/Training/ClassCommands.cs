namespace FitnessClub.Application.Training;

// Вхідні дані операцій Training
public sealed record ScheduleClassCommand(string? Title, string? Coach, DateTime StartsAt, int DurationMinutes, int Capacity);

public sealed record BookClassCommand(Guid MemberId);
