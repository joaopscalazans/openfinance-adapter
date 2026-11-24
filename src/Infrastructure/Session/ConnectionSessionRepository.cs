using System.Text.Json;
using Application.Abstractions.Session;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Caching.Distributed;

namespace Infrastructure.Session;

public sealed class ConnectionSessionRepository : IConnectionSessionRepository
{
    private const string CacheKeyPrefix = "connection-session:";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;

    public ConnectionSessionRepository(IDistributedCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task SaveAsync(ConnectionSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        await WriteAsync(session, cancellationToken);
    }

    public async Task<ConnectionSession?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        var json = await _cache.GetStringAsync(GetCacheKey(id), cancellationToken);
        if (json is null)
        {
            return null;
        }

        var snapshot = JsonSerializer.Deserialize<ConnectionSessionSnapshot>(json, SerializerOptions)
                       ?? throw new JsonException("The cached connection session is empty.");
        return ToEntity(snapshot);
    }

    public async Task UpdateAsync(ConnectionSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        await WriteAsync(session, cancellationToken);
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _cache.RemoveAsync(GetCacheKey(id), cancellationToken);
    }

    private Task WriteAsync(ConnectionSession session, CancellationToken cancellationToken)
    {
        var snapshot = ToSnapshot(session);
        var json = JsonSerializer.Serialize(snapshot, SerializerOptions);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = new DateTimeOffset(
                DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc))
        };

        return _cache.SetStringAsync(GetCacheKey(session.Id), json, options, cancellationToken);
    }

    private static string GetCacheKey(string id) => $"{CacheKeyPrefix}{id}";

    private static ConnectionSessionSnapshot ToSnapshot(ConnectionSession session)
    {
        var status = session.Status switch
        {
            ConnectionSessionStatus.Active => "ACTIVE",
            ConnectionSessionStatus.Consumed => "CONSUMED",
            ConnectionSessionStatus.Revoked => "REVOKED",
            _ => throw new ArgumentOutOfRangeException(nameof(session), "Unknown connection session status.")
        };

        return new ConnectionSessionSnapshot
        {
            Id = session.Id,
            ConnectionId = session.ConnectionId,
            UserId = session.UserId,
            Status = status,
            CreatedAt = session.CreatedAt,
            ExpiresAt = session.ExpiresAt,
            UpdatedAt = session.UpdatedAt
        };
    }

    private static ConnectionSession ToEntity(ConnectionSessionSnapshot snapshot)
    {
        var session = ConnectionSession.Create(
            snapshot.Id,
            snapshot.ConnectionId,
            snapshot.UserId,
            snapshot.CreatedAt);

        if (snapshot.ExpiresAt != session.ExpiresAt)
        {
            throw new JsonException("The cached connection session has an invalid expiration time.");
        }

        switch (snapshot.Status)
        {
            case "ACTIVE" when snapshot.UpdatedAt == snapshot.CreatedAt:
                return session;
            case "CONSUMED":
                session.Consume(snapshot.UpdatedAt);
                return session;
            case "REVOKED":
                session.Revoke(snapshot.UpdatedAt);
                return session;
            default:
                throw new JsonException("The cached connection session has an invalid status or update time.");
        }
    }

    private sealed class ConnectionSessionSnapshot
    {
        public ConnectionSessionSnapshot()
        {
        }

        public string Id { get; set; } = string.Empty;
        public string ConnectionId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
