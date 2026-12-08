using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Training;

// Корінь агрегату контексту Training: групове заняття та записи на нього
public sealed class GroupClass : Entity
{
    public const int MinDuration = 30;
    public const int MaxDuration = 180;
    public const int MaxCapacity = 50;
    public static readonly TimeSpan CancelDeadline = TimeSpan.FromHours(2);

    private readonly List<Booking> _bookings = [];

    public ClassTitle Title { get; private set; } = null!;
    public string Coach { get; private set; } = "";
    public DateTime StartsAt { get; private set; }
    public int DurationMinutes { get; private set; }
    public int Capacity { get; private set; }

    // Версія для виявлення одночасних змін (останнє місце не продасться двічі)
    public int Version { get; private set; }

    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();
    public int FreePlaces => Capacity - _bookings.Count;

    private GroupClass() { } // для EF Core

    public GroupClass(ClassTitle title, string? coach, DateTime startsAt, int durationMinutes, int capacity, DateTime now)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
        var coachName = coach?.Trim();
        if (string.IsNullOrEmpty(coachName) || coachName.Length > 100)
            throw new DomainRuleException("Потрібно вказати тренера (до 100 символів).");
        if (startsAt <= now)
            throw new DomainRuleException("Заняття можна запланувати лише на майбутній час.");
        if (durationMinutes < MinDuration || durationMinutes > MaxDuration)
            throw new DomainRuleException($"Тривалість заняття — від {MinDuration} до {MaxDuration} хвилин.");
        if (capacity < 1 || capacity > MaxCapacity)
            throw new DomainRuleException($"Кількість місць — від 1 до {MaxCapacity}.");

        Coach = coachName;
        StartsAt = startsAt;
        DurationMinutes = durationMinutes;
        Capacity = capacity;
    }

    // Запис на заняття; агрегат захищає місткість і унікальність запису
    public Booking Book(Guid memberId, DateTime now)
    {
        if (memberId == Guid.Empty)
            throw new DomainRuleException("Потрібен ідентифікатор учасника.");
        if (now >= StartsAt)
            throw new DomainRuleException("Заняття вже розпочалося, запис закрито.");
        if (_bookings.Any(b => b.MemberId == memberId))
            throw new DomainRuleException("Учасник уже записаний на це заняття.");
        if (FreePlaces <= 0)
            throw new DomainRuleException("На занятті немає вільних місць.");

        var booking = new Booking(memberId, now);
        _bookings.Add(booking);
        Version++;
        return booking;
    }

    // Скасування запису не пізніше ніж за 2 години до початку
    public void CancelBooking(Guid memberId, DateTime now)
    {
        var booking = _bookings.FirstOrDefault(b => b.MemberId == memberId)
            ?? throw new DomainRuleException("Учасник не записаний на це заняття.");
        if (StartsAt - now < CancelDeadline)
            throw new DomainRuleException("Скасувати запис можна не пізніше ніж за 2 години до початку.");

        _bookings.Remove(booking);
        Version++;
    }
}
