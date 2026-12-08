using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Application.Membership.Plans;
using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Сценарії контексту Membership
public sealed class MemberService(IMemberStore store, IMembershipPlanCatalog plans, IEventBus events, TimeProvider clock)
    : IMemberService
{
    private DateTime Now => clock.GetLocalNow().DateTime;
    private DateOnly Today => DateOnly.FromDateTime(Now);

    public async Task<IReadOnlyList<MemberDto>> List(CancellationToken ct = default) =>
        (await store.List(ct)).Select(m => MemberMapper.ToDto(m, Today)).ToArray();

    public async Task<MemberDto> Get(Guid id, CancellationToken ct = default) =>
        MemberMapper.ToDto(await Load(id, ct), Today);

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
        return MemberMapper.ToDto(member, Today);
    }

    public async Task<MemberDto> BuySubscription(Guid memberId, string? plan, DateOnly? startDate, CancellationToken ct = default)
    {
        var membershipPlan = plans.Get(plan); // невідомий тип відхиляє каталог
        var member = await Load(memberId, ct);
        var subscription = member.BuySubscription(membershipPlan, startDate ?? Today, Today); // правила перевіряє Domain
        await store.Save(ct);
        await events.Publish(new SubscriptionPurchased(member.Id, subscription.Plan,
            subscription.StartDate, subscription.EndDate, Now), ct);
        return MemberMapper.ToDto(member, Today);
    }

    private async Task<Member> Load(Guid id, CancellationToken ct) =>
        await store.Find(id, ct) ?? throw new NotFoundException("Учасника не знайдено.");
}
