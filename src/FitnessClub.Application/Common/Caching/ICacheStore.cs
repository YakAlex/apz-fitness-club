namespace FitnessClub.Application.Common.Caching;

// Розподілений кеш для результатів читання.
// Якщо сервер кешу недоступний, Get повертає null, а Set і Remove нічого не роблять
public interface ICacheStore
{
    Task<T?> Get<T>(string key) where T : class;
    Task Set<T>(string key, T value, TimeSpan ttl) where T : class;
    Task Remove(params string[] keys);
}
