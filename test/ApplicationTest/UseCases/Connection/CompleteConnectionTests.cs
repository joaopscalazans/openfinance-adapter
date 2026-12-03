using Application.Abstractions.Persistence;
using Application.Abstractions.Providers;
using Application.Abstractions.Session;
using Application.Exceptions;
using Application.UseCases.Connection;
using Domain.Entities;
using Domain.Enums;
using ConnectionEntity = Domain.Entities.Connection;

namespace ApplicationTest.UseCases.Connection;

public sealed class CompleteConnectionTests
{
    [Theory]
    [InlineData("SUCCESS")]
    [InlineData("PARTIAL_SUCCESS")]
    public async Task Execute_ValidatesItemAndActivatesConnection(string executionStatus)
    {
        var fixture = new Fixture(
            new ProviderItem("item-123", 42, "Institution", "UPDATED", executionStatus));

        var result = await fixture.Subject.Execute("session-123", fixture.Request);

        Assert.False(result.AlreadyRegistered);
        Assert.Equal(ConnectionStatus.Active, fixture.Connection.Status);
        Assert.Equal("pluggy", fixture.Connection.ProviderId);
        Assert.Equal("42", fixture.Connection.FinancialInstitutionId);
        Assert.Equal("item-123", fixture.Connection.ExternalConnectionId);
        Assert.Equal(1, fixture.Repository.UpdateCalls);
        Assert.Equal("item-123", fixture.Provider.RequestedExternalId);
    }

    [Fact]
    public async Task Execute_WhenItemDoesNotMatchInstitution_DoesNotPersistDetails()
    {
        var fixture = new Fixture(new ProviderItem("item-123", 99, "Other", "UPDATED", "SUCCESS"));

        await Assert.ThrowsAsync<ValidationException>(
            () => fixture.Subject.Execute("session-123", fixture.Request));

        Assert.Equal(ConnectionStatus.Pending, fixture.Connection.Status);
        Assert.Null(fixture.Connection.ProviderId);
        Assert.Equal(0, fixture.Repository.UpdateCalls);
    }

    [Fact]
    public async Task Execute_WhenItemIsStillUpdating_ReportsProviderUnavailable()
    {
        var fixture = new Fixture(new ProviderItem("item-123", 42, "Institution", "UPDATING", "PROCESSING"));

        await Assert.ThrowsAsync<ProviderUnavailableException>(
            () => fixture.Subject.Execute("session-123", fixture.Request));

        Assert.Equal(ConnectionStatus.Pending, fixture.Connection.Status);
        Assert.Equal(0, fixture.Repository.UpdateCalls);
    }

    [Fact]
    public async Task Execute_WhenItemIsNotSuccessful_DoesNotActivateConnection()
    {
        var fixture = new Fixture(new ProviderItem("item-123", 42, "Institution", "UPDATED", "ERROR"));

        await Assert.ThrowsAsync<ValidationException>(
            () => fixture.Subject.Execute("session-123", fixture.Request));

        Assert.Equal(ConnectionStatus.Pending, fixture.Connection.Status);
        Assert.Equal(0, fixture.Repository.UpdateCalls);
    }

    [Fact]
    public async Task Execute_WhenItemIsMissing_RejectsExternalId()
    {
        var fixture = new Fixture(null);

        await Assert.ThrowsAsync<ValidationException>(
            () => fixture.Subject.Execute("session-123", fixture.Request));

        Assert.Equal(0, fixture.Repository.UpdateCalls);
    }

    [Fact]
    public async Task Execute_WhenSameConnectionIsAlreadyActive_IsIdempotent()
    {
        var fixture = new Fixture(new ProviderItem("item-123", 42, "Institution", "UPDATED", "SUCCESS"));
        fixture.Connection.SetProviderDetails("pluggy", "42", DateTime.UtcNow, "Institution");
        fixture.Connection.Activate("item-123", DateTime.UtcNow);

        var result = await fixture.Subject.Execute("session-123", fixture.Request);

        Assert.True(result.AlreadyRegistered);
        Assert.Equal(0, fixture.Provider.RequestCount);
        Assert.Equal(0, fixture.Repository.UpdateCalls);
    }

    private sealed class Fixture
    {
        private readonly DateTime _now = DateTime.UtcNow;

        public Fixture(ProviderItem? item)
        {
            Connection = Domain.Entities.Connection.Create("user-123", _now);
            var session = ConnectionSession.Create(
                "session-123",
                Connection.Id.ToString(),
                "user-123",
                _now.AddMinutes(-1));
            session.Consume(_now);

            Sessions = new FakeSessionRepository(session);
            Repository = new FakeConnectionRepository(Connection);
            Provider = new FakeConnectionProvider(item);
            Subject = new CompleteConnection(Sessions, Repository, Provider, new FixedTimeProvider(_now));
            Request = new CompleteConnectionRequest("pluggy", "42", "Institution", "item-123");
        }

        public ConnectionEntity Connection { get; }
        public FakeConnectionRepository Repository { get; }
        public FakeConnectionProvider Provider { get; }
        public FakeSessionRepository Sessions { get; }
        public CompleteConnection Subject { get; }
        public CompleteConnectionRequest Request { get; }
    }

    private sealed class FakeSessionRepository(ConnectionSession session) : IConnectionSessionRepository
    {
        public Task SaveAsync(ConnectionSession value, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ConnectionSession?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult<ConnectionSession?>(id == session.Id ? session : null);

        public Task UpdateAsync(ConnectionSession value, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<bool> TryConsumeAsync(ConnectionSession value, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class FakeConnectionRepository(ConnectionEntity connection) : IConnectionRepository
    {
        public int UpdateCalls { get; private set; }

        public Task<ConnectionEntity> AddAsync(ConnectionEntity value, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ConnectionEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<ConnectionEntity?>(id == connection.Id ? connection : null);

        public Task<bool> UpdateAsync(ConnectionEntity value, CancellationToken cancellationToken = default)
        {
            UpdateCalls++;
            return Task.FromResult(true);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class FakeConnectionProvider(ProviderItem? item) : IConnectionProvider
    {
        public int RequestCount { get; private set; }
        public string? RequestedExternalId { get; private set; }

        public Task<string> CreateConnectTokenAsync(
            string clientUserId,
            string? oauthRedirectUri = null,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ProviderItem?> GetItemAsync(string itemId, CancellationToken cancellationToken = default)
        {
            RequestCount++;
            RequestedExternalId = itemId;
            return Task.FromResult(item);
        }

        public Task<IReadOnlyList<ProviderAccount>> GetAccountsAsync(
            string itemId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProviderAccount>>(Array.Empty<ProviderAccount>());

        public Task<ProviderTransactionPage> GetTransactionsAsync(
            string accountId,
            DateOnly? fromDate,
            DateOnly? toDate,
            string? cursor,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class FixedTimeProvider(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now, TimeSpan.Zero);
    }
}
