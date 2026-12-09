using FitnessClub.Application.Common.Caching;

namespace FitnessClub.Application.Training;

// Кешує розклад і картку заняття. Правила запису лишаються в ClassService,
// тут тільки читання з кешу та інвалідація після змін
public sealed class CachedClassService(ClassService inner, ICacheStore cache) : IClassService
{
    public const string ScheduleKey = "classes:schedule";
    public static string ClassKey(Guid id) => $"class:{id}";

    // Час життя записів у кеші: після нього дані знову беруться з БД
    public static readonly TimeSpan ScheduleTtl = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ClassTtl = TimeSpan.FromSeconds(60);

    public Task<IReadOnlyList<ClassListItemDto>> List(CancellationToken ct = default) =>
        GetOrLoad(ScheduleKey, ScheduleTtl, () => inner.List(ct));

    public Task<ClassDetailsDto> Get(Guid id, CancellationToken ct = default) =>
        GetOrLoad(ClassKey(id), ClassTtl, () => inner.Get(id, ct));

    public async Task<ClassDetailsDto> Schedule(ScheduleClassCommand command, CancellationToken ct = default)
    {
        var created = await inner.Schedule(command, ct);
        await cache.Remove(ScheduleKey); // у розкладі з'явилось нове заняття
        return created;
    }

    public async Task<BookingConfirmationDto> Book(Guid classId, BookClassCommand command, CancellationToken ct = default)
    {
        var confirmation = await inner.Book(classId, command, ct);
        await cache.Remove(ClassKey(classId), ScheduleKey); // змінилась кількість вільних місць
        return confirmation;
    }

    public async Task<ClassDetailsDto> CancelBooking(Guid classId, Guid memberId, CancellationToken ct = default)
    {
        var details = await inner.CancelBooking(classId, memberId, ct);
        await cache.Remove(ClassKey(classId), ScheduleKey);
        return details;
    }

    // Спершу кеш; якщо там немає (або кеш недоступний) — БД, і результат кладемо в кеш
    private async Task<T> GetOrLoad<T>(string key, TimeSpan ttl, Func<Task<T>> load) where T : class
    {
        var cached = await cache.Get<T>(key);
        if (cached is not null) return cached;
        var value = await load();
        await cache.Set(key, value, ttl);
        return value;
    }
}
