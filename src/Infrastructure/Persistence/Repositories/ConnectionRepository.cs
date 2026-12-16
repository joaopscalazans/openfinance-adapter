using Application.Abstractions.Persistence;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ConnectionRepository : IConnectionRepository
{
    private readonly OpenFinanceDbContext _context;

    public ConnectionRepository(OpenFinanceDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<Connection> AddAsync(Connection connection, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);

        await _context.Connections.AddAsync(connection, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return connection;
    }

    public async Task<Connection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Connections.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> UpdateAsync(Connection connection, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            _context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _context.Connections
            .Where(c => c.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
