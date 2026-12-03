namespace Application.UseCases.Connection;

public interface IListConnectionAccounts
{
    Task<ListConnectionAccountsResponse> Execute(
        Guid connectionId,
        CancellationToken cancellationToken = default);
}
