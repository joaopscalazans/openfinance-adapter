using Application.Abstractions.Providers;
using Application.Exceptions;
using Application.UseCases.Transactions;

namespace ApplicationTest.UseCases.Transactions;

public sealed class ListAccountTransactionsTests
{
    [Fact]
    public async Task Execute_PassesFiltersAndCursorAndMapsProviderPage()
    {
        const string accountId = "a658c848-e475-457b-8565-d1fffba127c4";
        var fromDate = new DateOnly(2026, 11, 1);
        var toDate = new DateOnly(2026, 11, 10);
        var provider = new FakeConnectionProvider(new ProviderTransactionPage(
        [
            new ProviderTransaction(
                "transaction-1",
                "Market payment",
                -154.30m,
                "BRL",
                new DateTimeOffset(2026, 11, 9, 14, 30, 0, TimeSpan.Zero),
                "PIX",
                "Food")
        ], "next-cursor"));
        var subject = new ListAccountTransactions(provider);

        var response = await subject.Execute(
            accountId,
            fromDate,
            toDate,
            "previous-cursor");

        Assert.Equal(accountId, response.AccountId);
        var item = Assert.Single(response.Items);
        Assert.Equal("transaction-1", item.Id);
        Assert.Equal(-154.30m, item.Amount);
        Assert.Equal("BRL", item.CurrencyCode);
        Assert.Equal("PIX", item.PaymentMethod);
        Assert.Equal("Food", item.Category);
        Assert.Equal("next-cursor", response.NextCursor);
        Assert.Equal(accountId, provider.RequestedAccountId);
        Assert.Equal(fromDate, provider.RequestedFromDate);
        Assert.Equal(toDate, provider.RequestedToDate);
        Assert.Equal("previous-cursor", provider.RequestedCursor);
    }

    [Fact]
    public async Task Execute_WhenAccountIdIsNotUuid_ThrowsValidationWithoutCallingProvider()
    {
        var provider = new FakeConnectionProvider(new ProviderTransactionPage([], null));
        var subject = new ListAccountTransactions(provider);

        await Assert.ThrowsAsync<ValidationException>(() => subject.Execute(
            "acc_334455",
            null,
            null,
            null));

        Assert.Null(provider.RequestedAccountId);
    }

    [Fact]
    public async Task Execute_WhenDateRangeIsReversed_ThrowsValidationWithoutCallingProvider()
    {
        var provider = new FakeConnectionProvider(new ProviderTransactionPage([], null));
        var subject = new ListAccountTransactions(provider);

        await Assert.ThrowsAsync<ValidationException>(() => subject.Execute(
            "a658c848-e475-457b-8565-d1fffba127c4",
            new DateOnly(2026, 11, 10),
            new DateOnly(2026, 11, 1),
            null));

        Assert.Null(provider.RequestedAccountId);
    }

    [Fact]
    public async Task Execute_WhenAccountIdIsEmpty_ThrowsValidationWithoutCallingProvider()
    {
        var provider = new FakeConnectionProvider(new ProviderTransactionPage([], null));
        var subject = new ListAccountTransactions(provider);

        await Assert.ThrowsAsync<ValidationException>(() => subject.Execute(
            " ",
            null,
            null,
            null));

        Assert.Null(provider.RequestedAccountId);
    }

    private sealed class FakeConnectionProvider(ProviderTransactionPage page)
        : IConnectionProvider
    {
        public string? RequestedAccountId { get; private set; }
        public DateOnly? RequestedFromDate { get; private set; }
        public DateOnly? RequestedToDate { get; private set; }
        public string? RequestedCursor { get; private set; }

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
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ProviderTransactionPage> GetTransactionsAsync(
            string accountId,
            DateOnly? fromDate,
            DateOnly? toDate,
            string? cursor,
            CancellationToken cancellationToken = default)
        {
            RequestedAccountId = accountId;
            RequestedFromDate = fromDate;
            RequestedToDate = toDate;
            RequestedCursor = cursor;
            return Task.FromResult(page);
        }
    }
}
