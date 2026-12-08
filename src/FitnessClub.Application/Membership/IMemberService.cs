namespace FitnessClub.Application.Membership;

// Сценарії контексту Membership для контролерів
public interface IMemberService
{
    Task<IReadOnlyList<MemberDto>> List(CancellationToken ct = default);
    Task<MemberDto> Get(Guid id, CancellationToken ct = default);
    Task<MemberDto> Register(string? fullName, string? email, CancellationToken ct = default);
    Task<MemberDto> BuySubscription(Guid memberId, string? plan, DateOnly? startDate, CancellationToken ct = default);
}
