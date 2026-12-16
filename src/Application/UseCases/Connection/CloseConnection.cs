using Application.Abstractions.Persistence;
using Application.Abstractions.Session;
using Application.Exceptions;
using Domain.Enums;

namespace Application.UseCases.Connection;

public sealed class CloseConnection : ICloseConnection
{
    private readonly IConnectionSessionRepository _sessionRepository;
    private readonly IConnectionRepository _connectionRepository;
    private readonly TimeProvider _timeProvider;

    public CloseConnection(
        IConnectionSessionRepository sessionRepository,
        IConnectionRepository connectionRepository,
        TimeProvider timeProvider)
    {
        _sessionRepository = sessionRepository;
        _connectionRepository = connectionRepository;
        _timeProvider = timeProvider;
    }

    public async Task Execute(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (session is null || now >= session.ExpiresAt)
        {
            throw new ConnectionSessionNotFoundException();
        }

        if (session.Status == ConnectionSessionStatus.Revoked)
        {
            throw new ConnectionSessionRevokedException();
        }

        if (session.Status != ConnectionSessionStatus.Consumed ||
            !Guid.TryParse(session.ConnectionId, out var connectionId))
        {
            throw new ConnectionConflictException("Connection session has not been consumed.");
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken)
                             ?? throw new ConnectionSessionNotFoundException();

            if (connection.Status != ConnectionStatus.Pending)
            {
                return;
            }

            connection.Disconnect(_timeProvider.GetUtcNow().UtcDateTime);
            if (await _connectionRepository.UpdateAsync(connection, cancellationToken))
            {
                return;
            }
        }

        var latest = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken);
        if (latest?.Status == ConnectionStatus.Pending)
        {
            throw new ConnectionConflictException("Connection changed while closing the interaction.");
        }
    }
}
