namespace Application.Abstractions.Providers;

public interface IConnectionProvider
{
    Task<string> CreateConnectTokenAsync(
        string clientUserId,
        string? oauthRedirectUri = null,
        CancellationToken cancellationToken = default);
    Task<ProviderItem?> GetItemAsync(string itemId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProviderAccount>> GetAccountsAsync(
        string itemId,
        CancellationToken cancellationToken = default);
    Task<ProviderTransactionPage> GetTransactionsAsync(
        string accountId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? cursor,
        CancellationToken cancellationToken = default);
}

public sealed record ProviderItem(
    string Id,
    int ConnectorId,
    string? ConnectorName,
    string Status,
    string ExecutionStatus);

public sealed record ProviderAccount(
    string Id,
    string Name,
    string Type,
    string Subtype,
    decimal Balance,
    string CurrencyCode,
    string? Number);

public sealed record ProviderTransactionPage(
    IReadOnlyList<ProviderTransaction> Transactions,
    string? NextCursor);

public sealed record ProviderTransaction(
    string Id,
    string Description,
    decimal Amount,
    string CurrencyCode,
    DateTimeOffset Date,
    string? PaymentMethod,
    string? Category);
