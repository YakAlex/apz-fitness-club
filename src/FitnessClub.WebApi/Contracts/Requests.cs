namespace FitnessClub.WebApi.Contracts;

// Тіла HTTP-запитів
public sealed record RegisterMemberRequest(string? FullName, string? Email);

public sealed record BuySubscriptionRequest(string? Plan, DateOnly? StartDate);

public sealed record ScheduleClassRequest(string? Title, string? Coach, DateTime StartsAt, int DurationMinutes, int Capacity);

public sealed record BookClassRequest(Guid MemberId);
