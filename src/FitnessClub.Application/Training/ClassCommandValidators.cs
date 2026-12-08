using FitnessClub.Domain.Training;
using FluentValidation;

namespace FitnessClub.Application.Training;

// Перевірка вхідних даних планування заняття
public sealed class ScheduleClassCommandValidator : AbstractValidator<ScheduleClassCommand>
{
    // Години роботи клубу
    public static readonly TimeOnly OpensAt = new(7, 0);
    public static readonly TimeOnly ClosesAt = new(22, 0);

    public ScheduleClassCommandValidator(TimeProvider clock)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.Title)
            .NotEmpty().WithMessage("Вкажіть назву заняття.")
            .MaximumLength(80).WithMessage("Назва заняття має містити не більше 80 символів.");

        RuleFor(c => c.Coach)
            .NotEmpty().WithMessage("Вкажіть тренера.")
            .MaximumLength(100).WithMessage("Ім'я тренера має містити не більше 100 символів.");

        RuleFor(c => c.DurationMinutes)
            .InclusiveBetween(GroupClass.MinDuration, GroupClass.MaxDuration)
            .WithMessage($"Тривалість заняття — від {GroupClass.MinDuration} до {GroupClass.MaxDuration} хвилин.");

        RuleFor(c => c.Capacity)
            .InclusiveBetween(1, GroupClass.MaxCapacity)
            .WithMessage($"Кількість місць — від 1 до {GroupClass.MaxCapacity}.");

        // Семантичні правила: заняття в майбутньому і в години роботи клубу (залежить від двох полів)
        RuleFor(c => c.StartsAt)
            .GreaterThan(_ => clock.GetLocalNow().DateTime).WithMessage("Заняття можна запланувати лише на майбутній час.")
            .Must((c, start) => InOpeningHours(start, c.DurationMinutes))
            .WithMessage($"Заняття має проходити в години роботи клубу: з {OpensAt:HH:mm} до {ClosesAt:HH:mm}.");
    }

    private static bool InOpeningHours(DateTime start, int durationMinutes)
    {
        var end = start.AddMinutes(durationMinutes);
        return TimeOnly.FromDateTime(start) >= OpensAt && end.Date == start.Date && TimeOnly.FromDateTime(end) <= ClosesAt;
    }
}

public sealed class BookClassCommandValidator : AbstractValidator<BookClassCommand>
{
    public BookClassCommandValidator()
    {
        RuleFor(c => c.MemberId).NotEmpty().WithMessage("Вкажіть ідентифікатор учасника.");
    }
}
