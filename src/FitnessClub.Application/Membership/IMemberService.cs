namespace FitnessClub.Application.Membership;

// Сценарії контексту Membership для контролерів
public interface IMemberService
{
    Task<IReadOnlyList<MemberListItemDto>> List(CancellationToken ct = default);
    Task<MemberDetailsDto> Get(Guid id, CancellationToken ct = default);
    Task<MemberDetailsDto> Register(RegisterMemberCommand command, CancellationToken ct = default);
    Task<MemberDetailsDto> BuySubscription(Guid memberId, BuySubscriptionCommand command, CancellationToken ct = default);
}
