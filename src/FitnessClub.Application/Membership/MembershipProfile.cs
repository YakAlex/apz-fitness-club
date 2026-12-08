using AutoMapper;
using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Мапінг Member -> DTO (однойменні поля зіставляються автоматично)
public sealed class MembershipProfile : Profile
{
    public MembershipProfile()
    {
        CreateMap<Subscription, SubscriptionDto>();

        CreateMap<Member, MemberListItemDto>()
            .ForMember(d => d.FullName, o => o.MapFrom(m => m.Name))
            .ForMember(d => d.HasActiveSubscription, o => o.MapFrom<HasActiveSubscriptionResolver>())
            .ForMember(d => d.ActiveUntil, o => o.MapFrom<ActiveUntilResolver>());

        CreateMap<Member, MemberDetailsDto>()
            .ForMember(d => d.FullName, o => o.MapFrom(m => m.Name))
            .ForMember(d => d.HasActiveSubscription, o => o.MapFrom<HasActiveSubscriptionResolver>())
            .ForMember(d => d.ActiveUntil, o => o.MapFrom<ActiveUntilResolver>())
            // Абонементи за датою початку
            .ForMember(d => d.Subscriptions, o => o.MapFrom(m => m.Subscriptions.OrderBy(s => s.StartDate)));
    }
}
