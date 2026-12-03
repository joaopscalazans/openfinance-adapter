using Application.Abstractions.Persistence;
using Application.Abstractions.Providers;
using Application.Abstractions.Session;
using Application.Exceptions;
using Domain.Entities;
using Domain.Enums;
using System.Globalization;

namespace Application.UseCases.Connection;

public sealed class CompleteConnection : ICompleteConnection
{
    private const string PluggyProviderId = "pluggy";
    private static readonly HashSet<string> SuccessfulExecutionStatuses =
        new(StringComparer.Ordinal)
        {
            "SUCCESS",
            "PARTIAL_SUCCESS"
        };

    private readonly IConnectionSessionRepository _sessionRepository;
    private readonly IConnectionRepository _connectionRepository;
    private readonly IConnectionProvider _connectionProvider;
    private readonly TimeProvider _timeProvider;

    public CompleteConnection(
        IConnectionSessionRepository sessionRepository,
        IConnectionRepository connectionRepository,
        IConnectionProvider connectionProvider,
        TimeProvider timeProvider)
    {
        _sessionRepository = sessionRepository;
        _connectionRepository = connectionRepository;
        _connectionProvider = connectionProvider;
        _timeProvider = timeProvider;
    }

    public async Task<CompleteConnectionResponse> Execute(
        string sessionId,
        CompleteConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        var session = await GetConsumedSessionAsync(sessionId, cancellationToken);
        if (!Guid.TryParse(session.ConnectionId, out var connectionId))
        {
            throw new ConnectionSessionNotFoundException();
        }

        var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken)
                         ?? throw new ConnectionSessionNotFoundException();
        var providerId = request.Provider.Trim().ToLowerInvariant();
        var institutionId = request.InstitutionId.Trim();
        var institutionName = request.InstitutionName.Trim();
        var externalId = request.ExternalId.Trim();

        if (HasProviderDetails(connection))
        {
            if (connection.Status == ConnectionStatus.Active &&
                Matches(connection, providerId, institutionId, institutionName) &&
                string.Equals(connection.ExternalConnectionId, externalId, StringComparison.Ordinal))
            {
                return new CompleteConnectionResponse(AlreadyRegistered: true);
            }

            if (!Matches(connection, providerId, institutionId, institutionName))
            {
                throw new ConnectionConflictException("Connection details were already registered with different values.");
            }
        }

        if (connection.Status != ConnectionStatus.Pending)
        {
            throw new ConnectionConflictException("Connection is not pending.");
        }

        var item = await _connectionProvider.GetItemAsync(externalId, cancellationToken);
        if (item is null || !string.Equals(item.Id, externalId, StringComparison.Ordinal))
        {
            throw new ValidationException("The external Item was not found or does not match the provided externalId.");
        }

        if (!string.Equals(
                item.ConnectorId.ToString(CultureInfo.InvariantCulture),
                institutionId,
                StringComparison.Ordinal))
        {
            throw new ValidationException("The external Item does not belong to the selected institution.");
        }

        if (string.Equals(item.Status, "UPDATING", StringComparison.Ordinal))
        {
            throw new ProviderUnavailableException("Pluggy Item is still being processed.");
        }

        if (!IsSuccessfulItem(item))
        {
            throw new ValidationException("The external Item has not completed successfully.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        connection.SetProviderDetails(
            providerId,
            institutionId,
            now,
            institutionName);
        connection.Activate(externalId, now);

        if (await _connectionRepository.UpdateAsync(connection, cancellationToken))
        {
            return new CompleteConnectionResponse(AlreadyRegistered: false);
        }

        var current = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken)
                      ?? throw new ConnectionSessionNotFoundException();
        if (current.Status == ConnectionStatus.Active &&
            Matches(current, providerId, institutionId, institutionName) &&
            string.Equals(current.ExternalConnectionId, externalId, StringComparison.Ordinal))
        {
            return new CompleteConnectionResponse(AlreadyRegistered: true);
        }

        throw new ConnectionConflictException("Connection changed while being activated.");
    }

    private async Task<ConnectionSession> GetConsumedSessionAsync(
        string sessionId,
        CancellationToken cancellationToken)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (session is null || now >= session.ExpiresAt)
        {
            throw new ConnectionSessionNotFoundException();
        }

        return session.Status switch
        {
            ConnectionSessionStatus.Consumed => session,
            ConnectionSessionStatus.Revoked => throw new ConnectionSessionRevokedException(),
            _ => throw new ConnectionConflictException("Connection session has not been consumed.")
        };
    }

    private static void ValidateRequest(CompleteConnectionRequest request)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Provider) ||
            string.IsNullOrWhiteSpace(request.InstitutionId) ||
            string.IsNullOrWhiteSpace(request.InstitutionName) ||
            string.IsNullOrWhiteSpace(request.ExternalId))
        {
            throw new ValidationException("Provider, InstitutionId, InstitutionName and ExternalId are required.");
        }

        if (!string.Equals(request.Provider.Trim(), PluggyProviderId, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("The requested provider is not supported.");
        }
    }

    private static bool HasProviderDetails(Domain.Entities.Connection connection) =>
        connection.ProviderId is not null ||
        connection.FinancialInstitutionId is not null ||
        connection.InstitutionName is not null;

    private static bool Matches(
        Domain.Entities.Connection connection,
        string providerId,
        string institutionId,
        string institutionName) =>
        string.Equals(connection.ProviderId, providerId, StringComparison.Ordinal) &&
        string.Equals(connection.FinancialInstitutionId, institutionId, StringComparison.Ordinal) &&
        string.Equals(connection.InstitutionName, institutionName, StringComparison.Ordinal);

    private static bool IsSuccessfulItem(ProviderItem item) =>
        string.Equals(item.Status, "UPDATED", StringComparison.Ordinal) &&
        SuccessfulExecutionStatuses.Contains(item.ExecutionStatus);
}
