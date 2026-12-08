namespace FitnessClub.Application.Training;

// DTO контексту Training

// Рядок розкладу
public sealed record ClassListItemDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = "";
    public string Coach { get; init; } = "";
    public DateTime StartsAt { get; init; }
    public DateTime EndsAt { get; init; }
    public int FreePlaces { get; init; }
}

// Картка заняття зі списком записів
public sealed record ClassDetailsDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = "";
    public string Coach { get; init; } = "";
    public DateTime StartsAt { get; init; }
    public DateTime EndsAt { get; init; }
    public int DurationMinutes { get; init; }
    public int Capacity { get; init; }
    public int FreePlaces { get; init; }
    public IReadOnlyList<BookingDto> Bookings { get; init; } = [];
}

// Запис у картці заняття
public sealed record BookingDto(Guid MemberId, DateTime BookedAt);

// Результат запису на заняття: плоский об'єкт з даними заняття і запису
public sealed record BookingConfirmationDto
{
    public Guid ClassId { get; init; }
    public string ClassTitle { get; init; } = "";
    public DateTime ClassStartsAt { get; init; }
    public int ClassFreePlaces { get; init; }
    public Guid MemberId { get; init; }
    public DateTime BookedAt { get; init; }
}
