using Application.Abstractions.Persistence;
using Domain.Entities;

namespace ApplicationTest.Helpers;

public class FakeConnectionRepository : IConnectionRepository
{
    public Connection? SavedConnection { get; private set; }
    public Guid? DeletedConnectionId { get; private set; }
    public Exception? ExceptionToThrowOnAdd { get; init; }
    public Exception? ExceptionToThrowOnDelete { get; init; }

    public Task<Connection> AddAsync(Connection connection, CancellationToken cancellationToken = default)
    {
        if (ExceptionToThrowOnAdd != null)
            throw ExceptionToThrowOnAdd;

        SavedConnection = connection;
        return Task.FromResult(connection);
    }

    public Task<Connection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(SavedConnection?.Id == id ? SavedConnection : null);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (ExceptionToThrowOnDelete != null)
            throw ExceptionToThrowOnDelete;

        DeletedConnectionId = id;
        return Task.CompletedTask;
    }
}
