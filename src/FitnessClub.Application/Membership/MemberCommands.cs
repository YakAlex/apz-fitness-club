namespace FitnessClub.Application.Membership;

// Вхідні дані операцій Membership
public sealed record RegisterMemberCommand(string? FullName, string? Email);

public sealed record BuySubscriptionCommand(string? Plan, DateOnly? StartDate);
