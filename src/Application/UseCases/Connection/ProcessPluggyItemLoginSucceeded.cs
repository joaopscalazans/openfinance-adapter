using System.Globalization;
using Application.Abstractions.Persistence;
using Application.Abstractions.Providers;
using Application.Exceptions;
using Domain.Entities;
using Domain.Enums;

namespace Application.UseCases.Connection;

public sealed class ProcessPluggyItemLoginSucceeded : IProcessPluggyItemLoginSucceeded
{
    private const string PluggyProviderId = "pluggy";
    private static readonly HashSet<string> SuccessfulExecutionStatuses =
        new(StringComparer.Ordinal)
        {
            "SUCCESS",
            "PARTIAL_SUCCESS"
        };

    private readonly IConnectionRepository _connectionRepository;
    private readonly IConnectionProvider _connectionProvider;
    private readonly IConnectionWebhookRepository _webhookRepository;
    private readonly TimeProvider _timeProvider;

    public ProcessPluggyItemLoginSucceeded(
        IConnectionRepository connectionRepository,
        IConnectionProvider connectionProvider,
        IConnectionWebhookRepository webhookRepository,
        TimeProvider timeProvider)
    {
        _connectionRepository = connectionRepository;
        _connectionProvider = connectionProvider;
        _webhookRepository = webhookRepository;
        _timeProvider = timeProvider;
    }

    public async Task Execute(
        PluggyItemLoginSucceededEvent webhookEvent,
        CancellationToken cancellationToken = default)
    {
        if (await _webhookRepository.HasProcessedEventAsync(webhookEvent.EventId, cancellationToken))
        {
            return;
        }

        if (!Guid.TryParse(webhookEvent.ClientUserId, out var connectionId) ||
            string.IsNullOrWhiteSpace(webhookEvent.ItemId))
        {
            await RecordEventAsync(webhookEvent.EventId, cancellationToken);
            return;
        }

        var item = await _connectionProvider.GetItemAsync(webhookEvent.ItemId, cancellationToken);
        if (item is null || !string.Equals(item.Id, webhookEvent.ItemId, StringComparison.Ordinal))
        {
            await RecordEventAsync(webhookEvent.EventId, cancellationToken);
            return;
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken);
            if (connection is null)
            {
                await RecordEventAsync(webhookEvent.EventId, cancellationToken);
                return;
            }

            if (connection.Status is ConnectionStatus.Active or ConnectionStatus.Disconnected)
            {
                await RecordEventAsync(webhookEvent.EventId, cancellationToken);
                return;
            }

            if (connection.Status != ConnectionStatus.Pending)
            {
                await RecordEventAsync(webhookEvent.EventId, cancellationToken);
                return;
            }

            if (connection.ProviderId is null || connection.FinancialInstitutionId is null)
            {
                throw new ProviderUnavailableException(
                    "Connection details have not been submitted yet; the webhook can be retried.");
            }

            if (!string.Equals(connection.ProviderId, PluggyProviderId, StringComparison.Ordinal) ||
                !string.Equals(
                    connection.FinancialInstitutionId,
                    item.ConnectorId.ToString(CultureInfo.InvariantCulture),
                    StringComparison.Ordinal))
            {
                await RecordEventAsync(webhookEvent.EventId, cancellationToken);
                return;
            }

            if (!IsSuccessfulItem(item))
            {
                if (string.Equals(item.Status, "UPDATING", StringComparison.Ordinal))
                {
                    throw new ProviderUnavailableException("Pluggy Item is still being processed.");
                }

                await RecordEventAsync(webhookEvent.EventId, cancellationToken);
                return;
            }

            connection.Activate(item.Id, _timeProvider.GetUtcNow().UtcDateTime);
            var result = await _webhookRepository.TryCommitActivationAsync(
                connection,
                webhookEvent.EventId,
                _timeProvider.GetUtcNow().UtcDateTime,
                cancellationToken);

            if (result is WebhookActivationResult.Committed or WebhookActivationResult.Duplicate)
            {
                return;
            }
        }

        var latest = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken);
        if (latest?.Status is ConnectionStatus.Active or ConnectionStatus.Disconnected)
        {
            await RecordEventAsync(webhookEvent.EventId, cancellationToken);
            return;
        }

        throw new ProviderUnavailableException("Connection changed while processing the Pluggy webhook.");
    }

    private async Task RecordEventAsync(string eventId, CancellationToken cancellationToken)
    {
        await _webhookRepository.RecordEventAsync(
            eventId,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
    }

    private static bool IsSuccessfulItem(ProviderItem item) =>
        string.Equals(item.Status, "UPDATED", StringComparison.Ordinal) &&
        SuccessfulExecutionStatuses.Contains(item.ExecutionStatus);
}
