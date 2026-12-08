using FitnessClub.Application.Common.Persistence;
using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Репозиторій групових занять (агрегат GroupClass разом із записами)
public interface IGroupClassRepository : IRepository<GroupClass>;
