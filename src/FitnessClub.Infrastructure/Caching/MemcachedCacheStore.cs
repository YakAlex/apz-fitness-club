using System.Text.Json;
using Enyim.Caching;
using FitnessClub.Application.Common.Caching;
using Microsoft.Extensions.Logging;

namespace FitnessClub.Infrastructure.Caching;

// Кеш на Memcached (клієнт Enyim). Значення зберігаються як JSON-рядки.
// Збій кешу не ламає запит: дані читаються з БД, а кеш 30 с не опитується,
// щоб кожен запит не чекав тайм-аут з'єднання
public sealed class MemcachedCacheStore(IMemcachedClient client, ILogger<MemcachedCacheStore> logger) : ICacheStore
{
    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(30);
    private DateTime pausedUntil = DateTime.MinValue;

    private bool Paused => DateTime.UtcNow < pausedUntil;

    public async Task<T?> Get<T>(string key) where T : class
    {
        if (Paused) return null;
        try
        {
            var result = await client.GetAsync<string>(key);
            if (result.Success && result.Value is not null)
            {
                logger.LogInformation("Кеш: влучання {Key}", key);
                return JsonSerializer.Deserialize<T>(result.Value);
            }
            if (result.StatusCode is null) // немає відповіді сервера (для «ключа немає» код 1)
                Pause(result.Message);
            else
                logger.LogInformation("Кеш: промах {Key}, читання з БД", key);
        }
        catch (Exception e)
        {
            Pause(e.Message);
        }
        return null;
    }

    public async Task Set<T>(string key, T value, TimeSpan ttl) where T : class
    {
        if (Paused) return;
        try
        {
            if (!await client.SetAsync(key, JsonSerializer.Serialize(value), ttl))
                Pause($"не вдалося зберегти {key}");
        }
        catch (Exception e)
        {
            Pause(e.Message);
        }
    }

    public async Task Remove(params string[] keys)
    {
        if (Paused) return; // застарілий запис, якщо лишився на сервері, зникне через TTL
        foreach (var key in keys)
        {
            try
            {
                await client.RemoveAsync(key);
                logger.LogInformation("Кеш: інвалідація {Key}", key);
            }
            catch (Exception e)
            {
                logger.LogWarning("Кеш: не вдалося видалити {Key} ({Error})", key, e.Message);
            }
        }
    }

    private void Pause(string error)
    {
        pausedUntil = DateTime.UtcNow + PauseAfterFailure;
        logger.LogWarning("Кеш недоступний ({Error}), 30 с дані читаються лише з БД", error);
    }
}
