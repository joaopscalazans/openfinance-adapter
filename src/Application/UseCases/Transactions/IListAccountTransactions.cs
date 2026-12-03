namespace Application.UseCases.Transactions;

public interface IListAccountTransactions
{
    Task<ListAccountTransactionsResponse> Execute(
        string accountId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? cursor,
        CancellationToken cancellationToken = default);
}
