using Application.Abstractions.Persistence;
using Application.Abstractions.Providers;
using Application.Exceptions;
using Domain.Enums;

namespace Application.UseCases.Connection;

public sealed class ListConnectionAccounts : IListConnectionAccounts
{
    private readonly IConnectionRepository _connectionRepository;
    private readonly IConnectionProvider _connectionProvider;

    public ListConnectionAccounts(
        IConnectionRepository connectionRepository,
        IConnectionProvider connectionProvider)
    {
        _connectionRepository = connectionRepository;
        _connectionProvider = connectionProvider;
    }

    public async Task<ListConnectionAccountsResponse> Execute(
        Guid connectionId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionRepository.GetByIdAsync(connectionId, cancellationToken)
                         ?? throw new ConnectionNotFoundException();

        if (connection.Status != ConnectionStatus.Active ||
            string.IsNullOrWhiteSpace(connection.ExternalConnectionId))
        {
            throw new ConnectionConflictException("Connection is not active.");
        }

        var providerAccounts = await _connectionProvider.GetAccountsAsync(
            connection.ExternalConnectionId,
            cancellationToken);

        var accounts = providerAccounts
            .Select(account => new ConnectionAccountResponse(
                account.Id,
                account.Name,
                account.Type,
                account.Subtype,
                account.Balance,
                account.CurrencyCode,
                account.Number,
                connection.InstitutionName))
            .ToArray();

        return new ListConnectionAccountsResponse(connection.Id, accounts);
    }
}

public sealed record ListConnectionAccountsResponse(
    Guid ConnectionId,
    IReadOnlyList<ConnectionAccountResponse> Accounts);

public sealed record ConnectionAccountResponse(
    string Id,
    string Name,
    string Type,
    string Subtype,
    decimal Balance,
    string CurrencyCode,
    string? AccountNumber,
    string? BankName);
