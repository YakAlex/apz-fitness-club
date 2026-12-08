namespace FitnessClub.Application.Notifications;

public sealed record NotificationDto(Guid Id, string Text, DateTime CreatedAt);
