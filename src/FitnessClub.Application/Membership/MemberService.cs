using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Domain.Common;
using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Сценарії контексту Membership
public sealed class MemberService(IMemberStore store, IEventBus events, TimeProvider clock) : IMembershipStatus
{
    private DateTime Now => clock.GetLocalNow().DateTime;
    private DateOnly Today => DateOnly.FromDateTime(Now);

    public async Task<IReadOnlyList<MemberDto>> List(CancellationToken ct = default) =>
        (await store.List(ct)).Select(ToDto).ToArray();

    public async Task<MemberDto> Get(Guid id, CancellationToken ct = default) =>
        ToDto(await Load(id, ct));

    public async Task<MemberDto> Register(string? fullName, string? email, CancellationToken ct = default)
    {
        var member = new Member(new PersonName(fullName), new Email(email), Today);
        // Пошта має бути унікальною серед усіх учасників
        if (await store.EmailExists(member.Email.Value, ct))
            throw new ConflictException("Учасник з такою електронною поштою вже зареєстрований.");
        await store.Add(member, ct);
        await store.Save(ct);
        // Подія публікується лише після успішного збереження
        await events.Publish(new MemberRegistered(member.Id, member.Name.Value, Now), ct);
        return ToDto(member);
    }

    public async Task<MemberDto> BuySubscription(Guid memberId, string? plan, DateOnly? startDate, CancellationToken ct = default)
    {
        if (!Enum.TryParse<MembershipPlan>(plan, ignoreCase: true, out var parsedPlan) || int.TryParse(plan, out _))
            throw new DomainRuleException("Невідомий тип абонемента. Допустимі: Monthly, Quarterly, Annual.");

        var member = await Load(memberId, ct);
        var subscription = member.BuySubscription(parsedPlan, startDate ?? Today, Today); // правила перевіряє Domain
        await store.Save(ct);
        await events.Publish(new SubscriptionPurchased(member.Id, subscription.Plan.ToString(),
            subscription.StartDate, subscription.EndDate, Now), ct);
        return ToDto(member);
    }

    public async Task<bool> HasActiveSubscription(Guid memberId, DateOnly date, CancellationToken ct)
    {
        var member = await store.Find(memberId, ct);
        return member is not null && member.HasActiveSubscription(date);
    }

    private async Task<Member> Load(Guid id, CancellationToken ct) =>
        await store.Find(id, ct) ?? throw new NotFoundException("Учасника не знайдено.");

    private MemberDto ToDto(Member m) => new(
        m.Id, m.Name.Value, m.Email.Value, m.RegisteredOn, m.HasActiveSubscription(Today),
        m.Subscriptions.OrderBy(s => s.StartDate)
            .Select(s => new SubscriptionDto(s.Id, s.Plan.ToString(), s.StartDate, s.EndDate)).ToArray());
}
