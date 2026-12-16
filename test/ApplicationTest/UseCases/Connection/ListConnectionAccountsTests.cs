using Application.Abstractions.Persistence;
using Application.Abstractions.Providers;
using Application.Exceptions;
using Application.UseCases.Connection;
using Domain.Enums;

namespace ApplicationTest.UseCases.Connection;

public sealed class ListConnectionAccountsTests
{
    [Fact]
    public async Task Execute_QueriesAccountsForActiveConnectionAndMapsInstitutionName()
    {
        var connection = CreateActiveConnection();
        var provider = new FakeConnectionProvider(
        [
            new ProviderAccount(
                "account-123",
                "Checking account",
                "BANK",
                "CHECKING_ACCOUNT",
                2500.75m,
                "BRL",
                "12345-6")
        ]);
        var subject = new ListConnectionAccounts(
            new FakeConnectionRepository(connection),
            provider);

        var response = await subject.Execute(connection.Id);

        Assert.Equal(connection.Id, response.ConnectionId);
        var account = Assert.Single(response.Accounts);
        Assert.Equal("account-123", account.Id);
        Assert.Equal("Checking account", account.Name);
        Assert.Equal("BANK", account.Type);
        Assert.Equal("CHECKING_ACCOUNT", account.Subtype);
        Assert.Equal(2500.75m, account.Balance);
        Assert.Equal("BRL", account.CurrencyCode);
        Assert.Equal("12345-6", account.AccountNumber);
        Assert.Equal("Example Bank", account.BankName);
        Assert.Equal("pluggy-item-123", provider.RequestedItemId);
    }

    [Fact]
    public async Task Execute_WhenConnectionDoesNotExist_ThrowsNotFoundWithoutCallingProvider()
    {
        var provider = new FakeConnectionProvider([]);
        var subject = new ListConnectionAccounts(
            new FakeConnectionRepository(null),
            provider);

        await Assert.ThrowsAsync<ConnectionNotFoundException>(
            () => subject.Execute(Guid.NewGuid()));

        Assert.Null(provider.RequestedItemId);
    }

    [Fact]
    public async Task Execute_WhenConnectionIsNotActive_ThrowsConflictWithoutCallingProvider()
    {
        var connection = Domain.Entities.Connection.Create("user-123", DateTime.UtcNow);
        var provider = new FakeConnectionProvider([]);
        var subject = new ListConnectionAccounts(
            new FakeConnectionRepository(connection),
            provider);

        await Assert.ThrowsAsync<ConnectionConflictException>(
            () => subject.Execute(connection.Id));

        Assert.Null(provider.RequestedItemId);
    }

    private static Domain.Entities.Connection CreateActiveConnection()
    {
        var now = DateTime.UtcNow;
        var connection = Domain.Entities.Connection.Create("user-123", now);
        connection.SetProviderDetails("pluggy", "42", now, "Example Bank");
        connection.Activate("pluggy-item-123", now);
        return connection;
    }

    private sealed class FakeConnectionRepository(Domain.Entities.Connection? connection)
        : IConnectionRepository
    {
        public Task<Domain.Entities.Connection> AddAsync(
            Domain.Entities.Connection value,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<Domain.Entities.Connection?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(connection?.Id == id ? connection : null);

        public Task<bool> UpdateAsync(
            Domain.Entities.Connection value,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class FakeConnectionProvider(IReadOnlyList<ProviderAccount> accounts)
        : IConnectionProvider
    {
        public string? RequestedItemId { get; private set; }

        public Task<string> CreateConnectTokenAsync(
            string clientUserId,
            string? oauthRedirectUri = null,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ProviderItem?> GetItemAsync(
            string itemId,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<ProviderAccount>> GetAccountsAsync(
            string itemId,
            CancellationToken cancellationToken = default)
        {
            RequestedItemId = itemId;
            return Task.FromResult(accounts);
        }

        public Task<ProviderTransactionPage> GetTransactionsAsync(
            string accountId,
            DateOnly? fromDate,
            DateOnly? toDate,
            string? cursor,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }
}
