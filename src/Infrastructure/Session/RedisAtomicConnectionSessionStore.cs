using StackExchange.Redis;

namespace Infrastructure.Session;

public sealed class eRedisAtomicConnectionSessionStore : IAtomicConnectionSessionStore
{
    private const string TryConsumeScript = """
        local raw = redis.call('GET', KEYS[1])
        if not raw then
            return 0
        end

        local current = cjson.decode(raw)
        local proposed = cjson.decode(ARGV[1])
        if current.status ~= 'ACTIVE' or proposed.status ~= 'CONSUMED' or current.id ~= proposed.id then
            return 0
        end

        local ttl = redis.call('PTTL', KEYS[1])
        if ttl <= 0 then
            return 0
        end

        redis.call('SET', KEYS[1], ARGV[1], 'PX', ttl)
        return 1
        """;

    private readonly IConnectionMultiplexer _connectionMultiplexer;

    public eRedisAtomicConnectionSessionStore(IConnectionMultiplexer connectionMultiplexer)
    {
        _connectionMultiplexer = connectionMultiplexer;
    }

    public async Task<bool> TryConsumeAsync(
        string redisKey,
        string consumedSessionJson,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await _connectionMultiplexer.GetDatabase().ScriptEvaluateAsync(
            TryConsumeScript,
            [redisKey],
            [consumedSessionJson]);
        return (long)result == 1;
    }
}
