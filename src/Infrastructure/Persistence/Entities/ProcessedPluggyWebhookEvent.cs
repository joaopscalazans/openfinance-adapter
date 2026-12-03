namespace Infrastructure.Persistence.Entities;

public sealed class ProcessedPluggyWebhookEvent
{
    private ProcessedPluggyWebhookEvent()
    {
    }

    public ProcessedPluggyWebhookEvent(string eventId, DateTime processedAt)
    {
        EventId = eventId;
        ProcessedAt = processedAt;
    }

    public string EventId { get; private set; } = string.Empty;
    public DateTime ProcessedAt { get; private set; }
}
