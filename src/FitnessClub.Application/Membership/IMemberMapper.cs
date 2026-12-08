using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Перетворення Member на DTO
public interface IMemberMapper
{
    MemberDto ToDto(Member member);
}
