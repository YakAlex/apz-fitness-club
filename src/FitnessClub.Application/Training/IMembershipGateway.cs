namespace FitnessClub.Application.Training;

// Що контексту Training потрібно від Membership (реалізація в Infrastructure)
public interface IMembershipGateway
{
    Task<bool> CanAttend(Guid memberId, DateOnly classDate, CancellationToken ct);
}
