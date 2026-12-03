using Application.Abstractions.Providers;
using Application.Abstractions.Session;
using Application.Exceptions;
using Domain.Enums;

namespace Application.UseCases.Connection;

public sealed class AccessConnectionSession : IAccessConnectionSession
{
    private static readonly TimeSpan ConnectTokenLifetime = TimeSpan.FromMinutes(30);

    private readonly IConnectionSessionRepository _sessionRepository;
    private readonly IConnectionProvider _connectionProvider;
    private readonly TimeProvider _timeProvider;

    public AccessConnectionSession(
        IConnectionSessionRepository sessionRepository,
        IConnectionProvider connectionProvider,
        TimeProvider timeProvider)
    {
        _sessionRepository = sessionRepository;
        _connectionProvider = connectionProvider;
        _timeProvider = timeProvider;
    }

    public async Task<AccessConnectionSessionResponse> Execute(
        string sessionId,
        string? oauthRedirectUri = null,
        CancellationToken cancellationToken = default)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        ThrowIfNotAccessible(session, now);

        var connectToken = await _connectionProvider.CreateConnectTokenAsync(
            session!.ConnectionId,
            oauthRedirectUri,
            cancellationToken);

        session.Consume(_timeProvider.GetUtcNow().UtcDateTime);
        if (!await _sessionRepository.TryConsumeAsync(session, cancellationToken))
        {
            var current = await _sessionRepository.GetByIdAsync(sessionId, cancellationToken);
            ThrowIfNotAccessible(current, _timeProvider.GetUtcNow().UtcDateTime);
            throw new ConnectionSessionConsumedException();
        }

        return new AccessConnectionSessionResponse(
            connectToken,
            (int)ConnectTokenLifetime.TotalSeconds);
    }

    private static void ThrowIfNotAccessible(Domain.Entities.ConnectionSession? session, DateTime now)
    {
        if (session is null || now >= session.ExpiresAt)
        {
            throw new ConnectionSessionNotFoundException();
        }

        switch (session.Status)
        {
            case ConnectionSessionStatus.Active:
                return;
            case ConnectionSessionStatus.Consumed:
                throw new ConnectionSessionConsumedException();
            case ConnectionSessionStatus.Revoked:
                throw new ConnectionSessionRevokedException();
            default:
                throw new ArgumentOutOfRangeException(nameof(session), "Unknown connection session status.");
        }
    }
}
