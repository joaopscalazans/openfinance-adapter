using Application.Abstractions.Providers;
using Application.Exceptions;

namespace Application.UseCases.Transactions;

public sealed class ListAccountTransactions : IListAccountTransactions
{
    private readonly IConnectionProvider _connectionProvider;

    public ListAccountTransactions(IConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task<ListAccountTransactionsResponse> Execute(
        string accountId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new ValidationException("AccountId cannot be empty.");
        }

        if (!Guid.TryParse(accountId, out _))
        {
            throw new ValidationException("AccountId must be a valid Pluggy account UUID.");
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationException("FromDate cannot be later than ToDate.");
        }

        var page = await _connectionProvider.GetTransactionsAsync(
            accountId,
            fromDate,
            toDate,
            cursor,
            cancellationToken);

        var items = page.Transactions
            .Select(transaction => new AccountTransactionResponse(
                transaction.Id,
                transaction.Description,
                transaction.Amount,
                transaction.CurrencyCode,
                transaction.Date,
                transaction.PaymentMethod,
                transaction.Category))
            .ToArray();

        return new ListAccountTransactionsResponse(accountId, items, page.NextCursor);
    }
}

public sealed record ListAccountTransactionsResponse(
    string AccountId,
    IReadOnlyList<AccountTransactionResponse> Items,
    string? NextCursor);

public sealed record AccountTransactionResponse(
    string Id,
    string Description,
    decimal Amount,
    string CurrencyCode,
    DateTimeOffset Date,
    string? PaymentMethod,
    string? Category);
