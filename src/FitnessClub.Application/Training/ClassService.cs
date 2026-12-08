using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Common.Persistence;
using FitnessClub.Application.Training.Events;
using FitnessClub.Domain.Common;
using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Сценарії контексту Training: розклад занять і записи учасників
public sealed class ClassService(IGroupClassRepository classes, IUnitOfWork unitOfWork, IMembershipGateway membership,
    IClassMapper mapper, IEventBus events, TimeProvider clock)
    : IClassService
{
    private DateTime Now => clock.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<ClassDto>> List(CancellationToken ct = default) =>
        (await classes.List(ct)).Select(mapper.ToDto).ToArray();

    public async Task<ClassDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.ToDto(await Load(id, ct));

    public async Task<ClassDto> Schedule(string? title, string? coach, DateTime startsAt, int durationMinutes,
        int capacity, CancellationToken ct = default)
    {
        var groupClass = new GroupClass(new ClassTitle(title), coach, startsAt, durationMinutes, capacity, Now);
        await classes.Add(groupClass, ct);
        await unitOfWork.SaveChanges(ct);
        return mapper.ToDto(groupClass);
    }

    public async Task<ClassDto> Book(Guid classId, Guid memberId, CancellationToken ct = default)
    {
        var groupClass = await Load(classId, ct);
        // Правило між контекстами: записатися може лише учасник з дійсним абонементом на дату заняття
        if (!await membership.CanAttend(memberId, DateOnly.FromDateTime(groupClass.StartsAt), ct))
            throw new DomainRuleException("Учасник не має дійсного абонемента на дату заняття.");
        groupClass.Book(memberId, Now);
        await unitOfWork.SaveChanges(ct);
        await events.Publish(new ClassBooked(groupClass.Id, groupClass.Title.Value, groupClass.StartsAt,
            memberId, groupClass.FreePlaces, Now), ct);
        return mapper.ToDto(groupClass);
    }

    public async Task<ClassDto> CancelBooking(Guid classId, Guid memberId, CancellationToken ct = default)
    {
        var groupClass = await Load(classId, ct);
        groupClass.CancelBooking(memberId, Now);
        await unitOfWork.SaveChanges(ct);
        await events.Publish(new BookingCancelled(groupClass.Id, groupClass.Title.Value, groupClass.StartsAt,
            memberId, Now), ct);
        return mapper.ToDto(groupClass);
    }

    private async Task<GroupClass> Load(Guid id, CancellationToken ct) =>
        await classes.GetById(id, ct) ?? throw new NotFoundException("Заняття не знайдено.");
}
