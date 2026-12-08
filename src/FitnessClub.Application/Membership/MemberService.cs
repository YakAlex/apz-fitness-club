using AutoMapper;
using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Common.Persistence;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Application.Membership.Plans;
using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Сценарії контексту Membership
public sealed class MemberService(IMemberRepository members, IUnitOfWork unitOfWork, IMembershipPlanCatalog plans,
    IMapper mapper, IEventBus events, TimeProvider clock)
    : IMemberService
{
    private DateTime Now => clock.GetLocalNow().DateTime;
    private DateOnly Today => DateOnly.FromDateTime(Now);

    public async Task<IReadOnlyList<MemberListItemDto>> List(CancellationToken ct = default) =>
        mapper.Map<IReadOnlyList<MemberListItemDto>>(await members.List(ct));

    public async Task<MemberDetailsDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.Map<MemberDetailsDto>(await Load(id, ct));

    public async Task<MemberDetailsDto> Register(RegisterMemberCommand command, CancellationToken ct = default)
    {
        var member = new Member(new PersonName(command.FullName), new Email(command.Email), Today);
        // Пошта має бути унікальною серед усіх учасників
        if (await members.IsEmailTaken(member.Email, ct))
            throw new ConflictException("Учасник з такою електронною поштою вже зареєстрований.");
        await members.Add(member, ct);
        await unitOfWork.SaveChanges(ct);
        // Подія публікується лише після успішного збереження
        await events.Publish(new MemberRegistered(member.Id, member.Name.Value, Now), ct);
        return mapper.Map<MemberDetailsDto>(member);
    }

    public async Task<MemberDetailsDto> BuySubscription(Guid memberId, BuySubscriptionCommand command, CancellationToken ct = default)
    {
        var membershipPlan = plans.Get(command.Plan); // невідомий тип відхиляє каталог
        var member = await Load(memberId, ct);
        var subscription = member.BuySubscription(membershipPlan, command.StartDate ?? Today, Today); // правила перевіряє Domain
        await unitOfWork.SaveChanges(ct);
        await events.Publish(new SubscriptionPurchased(member.Id, subscription.Plan,
            subscription.StartDate, subscription.EndDate, Now), ct);
        return mapper.Map<MemberDetailsDto>(member);
    }

    private async Task<Member> Load(Guid id, CancellationToken ct) =>
        await members.GetById(id, ct) ?? throw new NotFoundException("Учасника не знайдено.");
}
