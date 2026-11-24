using Application.Abstractions.Common;
using Application.Abstractions.Persistence;
using Application.Abstractions.Session;
using Application.Exceptions;
using Domain.Entities;

namespace Application.UseCases.Connection;

public class InitiateConnection : IInitiateConnection
{
    private readonly IConnectionRepository _connectionRepository;
    private readonly IConnectionSessionRepository _sessionRepository;
    private readonly ISessionIdGenerator _sessionIdGenerator;
    private readonly IRedirectUrlBuilder _redirectUrlBuilder;
    private readonly TimeProvider _timeProvider;

    public InitiateConnection(
        IConnectionRepository connectionRepository,
        IConnectionSessionRepository sessionRepository,
        ISessionIdGenerator sessionIdGenerator,
        IRedirectUrlBuilder redirectUrlBuilder,
        TimeProvider timeProvider)
    {
        _connectionRepository = connectionRepository;
        _sessionRepository = sessionRepository;
        _sessionIdGenerator = sessionIdGenerator;
        _redirectUrlBuilder = redirectUrlBuilder;
        _timeProvider = timeProvider;
    }

    public async Task<InitiateConnectionResponse> Execute(
        InitiateConnectionRequest request, 
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new ValidationException("UserId cannot be empty.");
        }

        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var newConnection = Domain.Entities.Connection.Create(Guid.NewGuid(), request.UserId, utcNow);

        var persistedConnection = await _connectionRepository.AddAsync(newConnection, cancellationToken);

        var sessionId = _sessionIdGenerator.Generate();
        var session = ConnectionSession.Create(
            sessionId, 
            persistedConnection.Id.ToString(), 
            request.UserId, 
            utcNow);

        try
        {
            await _sessionRepository.SaveAsync(session, cancellationToken);
        }
        catch (Exception sessionException)
        {
            try
            {
                await _connectionRepository.DeleteAsync(persistedConnection.Id, cancellationToken);
            }
            catch (Exception compensationException)
            {
                throw new AggregateException(
                    "Failed to initiate connection and compensation also failed.",
                    sessionException,
                    compensationException);
            }

            throw new ConnectionInitiationException(
                "Failed to initiate connection session.",
                sessionException);
        }

        var redirectUrl = _redirectUrlBuilder.Build(sessionId);
        return new InitiateConnectionResponse(persistedConnection.Id, redirectUrl);
    }
}
