using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Перетворення агрегату GroupClass на DTO
public interface IClassMapper
{
    ClassDto ToDto(GroupClass groupClass);
}
