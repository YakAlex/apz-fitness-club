using AutoMapper;
using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Common.Persistence;
using FitnessClub.Application.Training.Events;
using FitnessClub.Domain.Common;
using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Сценарії контексту Training: розклад занять і записи учасників
public sealed class ClassService(IGroupClassRepository classes, IUnitOfWork unitOfWork, IMembershipGateway membership,
    IMapper mapper, IEventBus events, TimeProvider clock)
    : IClassService
{
    private DateTime Now => clock.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<ClassListItemDto>> List(CancellationToken ct = default) =>
        mapper.Map<IReadOnlyList<ClassListItemDto>>(await classes.List(ct));

    public async Task<ClassDetailsDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.Map<ClassDetailsDto>(await Load(id, ct));

    public async Task<ClassDetailsDto> Schedule(ScheduleClassCommand command, CancellationToken ct = default)
    {
        var groupClass = new GroupClass(new ClassTitle(command.Title), command.Coach, command.StartsAt,
            command.DurationMinutes, command.Capacity, Now);
        await classes.Add(groupClass, ct);
        await unitOfWork.SaveChanges(ct);
        return mapper.Map<ClassDetailsDto>(groupClass);
    }

    public async Task<BookingConfirmationDto> Book(Guid classId, BookClassCommand command, CancellationToken ct = default)
    {
        var memberId = command.MemberId;
        var groupClass = await Load(classId, ct);
        // Правило між контекстами: записатися може лише учасник з дійсним абонементом на дату заняття
        if (!await membership.CanAttend(memberId, DateOnly.FromDateTime(groupClass.StartsAt), ct))
            throw new DomainRuleException("Учасник не має дійсного абонемента на дату заняття.");
        var booking = groupClass.Book(memberId, Now);
        await unitOfWork.SaveChanges(ct);
        await events.Publish(new ClassBooked(groupClass.Id, groupClass.Title.Value, groupClass.StartsAt,
            memberId, groupClass.FreePlaces, Now), ct);
        return mapper.Map<BookingConfirmationDto>(new BookingResult(groupClass, booking));
    }

    public async Task<ClassDetailsDto> CancelBooking(Guid classId, Guid memberId, CancellationToken ct = default)
    {
        var groupClass = await Load(classId, ct);
        groupClass.CancelBooking(memberId, Now);
        await unitOfWork.SaveChanges(ct);
        await events.Publish(new BookingCancelled(groupClass.Id, groupClass.Title.Value, groupClass.StartsAt,
            memberId, Now), ct);
        return mapper.Map<ClassDetailsDto>(groupClass);
    }

    private async Task<GroupClass> Load(Guid id, CancellationToken ct) =>
        await classes.GetById(id, ct) ?? throw new NotFoundException("Заняття не знайдено.");
}
