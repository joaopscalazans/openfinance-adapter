using Application.Abstractions.Persistence;
using Application.Abstractions.Session;
using Application.Exceptions;
using Domain.Entities;
using Domain.Enums;

namespace Application.UseCases.Connection;

public sealed class CompleteConnection : ICompleteConnection
{
    private const string PluggyProviderId = "pluggy";

    private readonly IConnectionSessionRepository _sessionRepository;
    private readonly IConnectionRepository _connectionRepository;
    private readonly TimeProvider _timeProvider;

    public CompleteConnection(
        IConnectionSessionRepository sessionRepository,
        IConnectionRepository connectionRepository,
        TimeProvider timeProvider)
    {
        _sessionRepository = sessionRepository;
        _connectionRepository = connectionRepository;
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

        if (HasProviderDetails(connection))
        {
            if (Matches(connection, providerId, institutionId, institutionName))
            {
                return new CompleteConnectionResponse(AlreadyRegistered: true);
            }

            throw new ConnectionConflictException("Connection details were already registered with different values.");
        }

        if (connection.Status != ConnectionStatus.Pending)
        {
            throw new ConnectionConflictException("Connection is not pending.");
        }

        connection.SetProviderDetails(
            providerId,
            institutionId,
            _timeProvider.GetUtcNow().UtcDateTime,
            institutionName);

        if (await _connectionRepository.UpdateAsync(connection, cancellationToken))
        {
            return new CompleteConnectionResponse(AlreadyRegistered: false);
        }

        var current = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken)
                      ?? throw new ConnectionSessionNotFoundException();
        if (Matches(current, providerId, institutionId, institutionName))
        {
            return new CompleteConnectionResponse(AlreadyRegistered: true);
        }

        throw new ConnectionConflictException("Connection changed while registering its details.");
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
            string.IsNullOrWhiteSpace(request.InstitutionName))
        {
            throw new ValidationException("Provider, InstitutionId and InstitutionName are required.");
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
}
