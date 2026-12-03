using System.Text.Json;
using Application.Abstractions.Session;
using Domain.Entities;
using Domain.Enums;
using StackExchange.Redis;

namespace Infrastructure.Session;

public sealed class ConnectionSessionRepository : IConnectionSessionRepository
{
    private const string RedisInstanceName = "OpenFinance:";
    private const string CacheKeyPrefix = "connection-session:";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly IAtomicConnectionSessionStore _atomicStore;

    public ConnectionSessionRepository(
        IConnectionMultiplexer connectionMultiplexer,
        IAtomicConnectionSessionStore atomicStore)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _atomicStore = atomicStore ?? throw new ArgumentNullException(nameof(atomicStore));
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

        var value = await _connectionMultiplexer.GetDatabase().StringGetAsync(GetRedisKey(id));
        if (value.IsNullOrEmpty)
        {
            return null;
        }

        var snapshot = JsonSerializer.Deserialize<ConnectionSessionSnapshot>(value.ToString(), SerializerOptions)
                       ?? throw new JsonException("The cached connection session is empty.");
        return ToEntity(snapshot);
    }

    public async Task UpdateAsync(ConnectionSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        await WriteAsync(session, cancellationToken);
    }

    public async Task<bool> TryConsumeAsync(
        ConnectionSession consumedSession,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(consumedSession);
        if (consumedSession.Status != ConnectionSessionStatus.Consumed)
        {
            throw new ArgumentException("Session must be consumed before it can be persisted.", nameof(consumedSession));
        }

        var json = JsonSerializer.Serialize(ToSnapshot(consumedSession), SerializerOptions);
        var redisKey = GetRedisKey(consumedSession.Id);
        return await _atomicStore.TryConsumeAsync(redisKey, json, cancellationToken);
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        cancellationToken.ThrowIfCancellationRequested();
        return _connectionMultiplexer.GetDatabase().KeyDeleteAsync(GetRedisKey(id));
    }

    private Task WriteAsync(ConnectionSession session, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var expiresAtUtc = DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc);
        var ttl = expiresAtUtc - DateTime.UtcNow;
        if (ttl <= TimeSpan.Zero)
        {
            return Task.CompletedTask;
        }

        var snapshot = ToSnapshot(session);
        var json = JsonSerializer.Serialize(snapshot, SerializerOptions);

        return _connectionMultiplexer.GetDatabase().StringSetAsync(GetRedisKey(session.Id), json, ttl);
    }

    private static string GetRedisKey(string id) => $"{RedisInstanceName}{CacheKeyPrefix}{id}";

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
