using Application.Exceptions;
using Application.UseCases.Connection;
using ApplicationTest.Helpers;
using Domain.Enums;

namespace ApplicationTest.UseCases.Connection;

public class InitiateConnectionTests
{
    private readonly DateTimeOffset _fixedTime = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
    private readonly FakeSessionIdGenerator _idGenerator = new("test_session_id_base64==");
    private readonly FakeRedirectUrlBuilder _urlBuilder = new();

    [Fact]
    public async Task Execute_WhenRequestIsValid_ShouldCreateConnectionAndSessionAndReturnResponse()
    {
        // Arrange
        var connectionRepo = new FakeConnectionRepository();
        var sessionRepo = new FakeSessionRepository();
        var timeProvider = new FakeTimeProvider(_fixedTime);

        var useCase = new InitiateConnection(
            connectionRepo,
            sessionRepo,
            _idGenerator,
            _urlBuilder,
            timeProvider);

        var request = new InitiateConnectionRequest("user_123");

        // Act
        var response = await useCase.Execute(request);

        // Assert
        Assert.NotNull(response);
        Assert.NotEqual(Guid.Empty, response.ConnectionId);
        Assert.Equal("https://connect.example.com/session/test_session_id_base64==", response.RedirectUrl);

        // Verify connection in repository
        var savedConnection = connectionRepo.SavedConnection;
        Assert.NotNull(savedConnection);
        Assert.Equal(response.ConnectionId, savedConnection.Id);
        Assert.Equal("user_123", savedConnection.UserId);
        Assert.Equal(ConnectionStatus.Pending, savedConnection.Status);
        Assert.Null(savedConnection.ProviderId);
        Assert.Null(savedConnection.FinancialInstitutionId);
        Assert.Null(savedConnection.ExternalConnectionId);
        Assert.Equal(_fixedTime.UtcDateTime, savedConnection.CreatedAt);

        // Verify session in repository
        var savedSession = sessionRepo.SavedSession;
        Assert.NotNull(savedSession);
        Assert.Equal("test_session_id_base64==", savedSession.Id);
        Assert.Equal(response.ConnectionId.ToString(), savedSession.ConnectionId);
        Assert.Equal("user_123", savedSession.UserId);
        Assert.Equal(ConnectionSessionStatus.Active, savedSession.Status);
        Assert.Equal(_fixedTime.UtcDateTime, savedSession.CreatedAt);
        Assert.Equal(_fixedTime.UtcDateTime.AddMinutes(30), savedSession.ExpiresAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Execute_WhenUserIdIsInvalid_ShouldThrowValidationException(string? userId)
    {
        // Arrange
        var connectionRepo = new FakeConnectionRepository();
        var sessionRepo = new FakeSessionRepository();
        var timeProvider = new FakeTimeProvider(_fixedTime);

        var useCase = new InitiateConnection(
            connectionRepo,
            sessionRepo,
            _idGenerator,
            _urlBuilder,
            timeProvider);

        var request = new InitiateConnectionRequest(userId!);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ValidationException>(() => useCase.Execute(request));
        Assert.Equal("UserId cannot be empty.", ex.Message);
        Assert.Null(connectionRepo.SavedConnection);
        Assert.Null(sessionRepo.SavedSession);
    }

    [Fact]
    public async Task Execute_WhenRequestIsNull_ShouldThrowValidationException()
    {
        // Arrange
        var connectionRepo = new FakeConnectionRepository();
        var sessionRepo = new FakeSessionRepository();
        var timeProvider = new FakeTimeProvider(_fixedTime);

        var useCase = new InitiateConnection(
            connectionRepo,
            sessionRepo,
            _idGenerator,
            _urlBuilder,
            timeProvider);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ValidationException>(() => useCase.Execute(null!));
        Assert.Equal("UserId cannot be empty.", ex.Message);
    }

    [Fact]
    public async Task Execute_WhenConnectionRepositoryFails_ShouldThrowAndNotCallSessionRepository()
    {
        // Arrange
        var dbException = new InvalidOperationException("Database connection failure");
        var connectionRepo = new FakeConnectionRepository { ExceptionToThrowOnAdd = dbException };
        var sessionRepo = new FakeSessionRepository();
        var timeProvider = new FakeTimeProvider(_fixedTime);

        var useCase = new InitiateConnection(
            connectionRepo,
            sessionRepo,
            _idGenerator,
            _urlBuilder,
            timeProvider);

        var request = new InitiateConnectionRequest("user_123");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => useCase.Execute(request));
        Assert.Same(dbException, ex);
        Assert.Null(sessionRepo.SavedSession);
    }

    [Fact]
    public async Task Execute_WhenSessionRepositoryFails_ShouldCompensateAndThrowConnectionInitiationException()
    {
        // Arrange
        var redisException = new TimeoutException("Redis unavailable");
        var connectionRepo = new FakeConnectionRepository();
        var sessionRepo = new FakeSessionRepository { ExceptionToThrowOnSave = redisException };
        var timeProvider = new FakeTimeProvider(_fixedTime);

        var useCase = new InitiateConnection(
            connectionRepo,
            sessionRepo,
            _idGenerator,
            _urlBuilder,
            timeProvider);

        var request = new InitiateConnectionRequest("user_123");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConnectionInitiationException>(() => useCase.Execute(request));
        Assert.Equal("Failed to initiate connection session.", ex.Message);
        Assert.Same(redisException, ex.InnerException);

        // Verify compensation occurred: connection was deleted
        Assert.NotNull(connectionRepo.SavedConnection);
        Assert.Equal(connectionRepo.SavedConnection.Id, connectionRepo.DeletedConnectionId);
    }

    [Fact]
    public async Task Execute_WhenSessionRepositoryAndCompensationBothFail_ShouldThrowAggregateException()
    {
        // Arrange
        var redisException = new TimeoutException("Redis unavailable");
        var compensationException = new InvalidOperationException("Failed to delete connection during compensation");

        var connectionRepo = new FakeConnectionRepository { ExceptionToThrowOnDelete = compensationException };
        var sessionRepo = new FakeSessionRepository { ExceptionToThrowOnSave = redisException };
        var timeProvider = new FakeTimeProvider(_fixedTime);

        var useCase = new InitiateConnection(
            connectionRepo,
            sessionRepo,
            _idGenerator,
            _urlBuilder,
            timeProvider);

        var request = new InitiateConnectionRequest("user_123");

        // Act & Assert
        var aggregateEx = await Assert.ThrowsAsync<AggregateException>(() => useCase.Execute(request));
        Assert.StartsWith("Failed to initiate connection and compensation also failed.", aggregateEx.Message);
        Assert.Equal(2, aggregateEx.InnerExceptions.Count);
        Assert.Contains(redisException, aggregateEx.InnerExceptions);
        Assert.Contains(compensationException, aggregateEx.InnerExceptions);
    }
}
