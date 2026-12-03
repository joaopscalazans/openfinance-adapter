namespace Infrastructure.Session;

public interface IAtomicConnectionSessionStore
{
    Task<bool> TryConsumeAsync(
        string redisKey,
        string consumedSessionJson,
        CancellationToken cancellationToken = default);
}
