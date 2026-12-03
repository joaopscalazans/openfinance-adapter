using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IConnectionRepository
{
    Task<Connection> AddAsync(Connection connection, CancellationToken cancellationToken = default);
    Task<Connection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Connection connection, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
