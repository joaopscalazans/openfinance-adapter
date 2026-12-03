using Domain.Entities;

namespace Application.Abstractions.Session;

public interface IConnectionSessionRepository
{
    Task SaveAsync(ConnectionSession session, CancellationToken cancellationToken = default);
    Task<ConnectionSession?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task UpdateAsync(ConnectionSession session, CancellationToken cancellationToken = default);
    Task<bool> TryConsumeAsync(ConnectionSession consumedSession, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
