using System.Text.Json;
using FitnessClub.Application.Common.Events;
using Microsoft.Extensions.Logging;

namespace FitnessClub.Infrastructure.Messaging;

// Записує будь-яку подію в журнал
public sealed class EventLogHandler<TEvent>(ILogger<EventLogHandler<TEvent>> logger) : IEventHandler<TEvent>
    where TEvent : IEvent
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public Task Handle(TEvent @event, CancellationToken ct)
    {
        logger.LogInformation("Подія {Event}: {Data}", typeof(TEvent).Name, JsonSerializer.Serialize(@event, Json));
        return Task.CompletedTask;
    }
}
