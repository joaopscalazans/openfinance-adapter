using Application.Abstractions.Session;
using Domain.Entities;

namespace ApplicationTest.Helpers;

public class FakeSessionRepository : IConnectionSessionRepository
{
    public ConnectionSession? SavedSession { get; private set; }
    public Exception? ExceptionToThrowOnSave { get; init; }

    public Task SaveAsync(ConnectionSession session, CancellationToken cancellationToken = default)
    {
        if (ExceptionToThrowOnSave != null)
            throw ExceptionToThrowOnSave;

        SavedSession = session;
        return Task.CompletedTask;
    }

    public Task<ConnectionSession?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(SavedSession?.Id == id ? SavedSession : null);
    }

    public Task UpdateAsync(ConnectionSession session, CancellationToken cancellationToken = default)
    {
        SavedSession = session;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (SavedSession?.Id == id)
            SavedSession = null;

        return Task.CompletedTask;
    }
}
