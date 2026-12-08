namespace FitnessClub.Application.Membership;

// Контракт Membership для інших контекстів: лише факт активного абонемента
public interface IMembershipStatus
{
    Task<bool> HasActiveSubscription(Guid memberId, DateOnly date, CancellationToken ct);
}
