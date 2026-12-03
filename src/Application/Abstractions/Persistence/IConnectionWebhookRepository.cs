using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IConnectionWebhookRepository
{
    Task<bool> HasProcessedEventAsync(string eventId, CancellationToken cancellationToken = default);
    Task<bool> RecordEventAsync(string eventId, DateTime processedAt, CancellationToken cancellationToken = default);
    Task<WebhookActivationResult> TryCommitActivationAsync(
        Connection connection,
        string eventId,
        DateTime processedAt,
        CancellationToken cancellationToken = default);
}

public enum WebhookActivationResult
{
    Committed,
    Duplicate,
    ConcurrencyConflict
}
