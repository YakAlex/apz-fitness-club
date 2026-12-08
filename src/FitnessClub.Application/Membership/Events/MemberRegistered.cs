using FitnessClub.Application.Common.Events;

namespace FitnessClub.Application.Membership.Events;

// У клубі зареєстровано нового учасника
public sealed record MemberRegistered(Guid MemberId, string FullName, DateTime OccurredAt) : IEvent;
