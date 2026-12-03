using Application.Abstractions.Persistence;
using Domain.Entities;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Infrastructure.Persistence.Repositories;

public class ConnectionRepository : IConnectionRepository, IConnectionWebhookRepository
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

    public Task<bool> HasProcessedEventAsync(string eventId, CancellationToken cancellationToken = default)
    {
        return _context.ProcessedPluggyWebhookEvents
            .AnyAsync(e => e.EventId == eventId, cancellationToken);
    }

    public async Task<bool> RecordEventAsync(
        string eventId,
        DateTime processedAt,
        CancellationToken cancellationToken = default)
    {
        _context.ProcessedPluggyWebhookEvents.Add(new ProcessedPluggyWebhookEvent(eventId, processedAt));

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            _context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<WebhookActivationResult> TryCommitActivationAsync(
        Connection connection,
        string eventId,
        DateTime processedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        _context.Connections.Update(connection);
        _context.ProcessedPluggyWebhookEvents.Add(new ProcessedPluggyWebhookEvent(eventId, processedAt));

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return WebhookActivationResult.Committed;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();
            return WebhookActivationResult.ConcurrencyConflict;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();
            return WebhookActivationResult.Duplicate;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _context.Connections
            .Where(c => c.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
