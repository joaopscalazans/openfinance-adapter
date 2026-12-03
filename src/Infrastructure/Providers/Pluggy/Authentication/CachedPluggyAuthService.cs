using Microsoft.Extensions.Caching.Distributed;

namespace Infrastructure.Providers.Pluggy.Authentication;

public class CachedPluggyAuthService : IPluggyAuthService
{
    private const string CacheKey = "pluggy:api_key";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(110);

    private readonly IPluggyAuthService _innerService;
    private readonly IDistributedCache _cache;

    public CachedPluggyAuthService(IPluggyAuthService innerService, IDistributedCache cache)
    {
        _innerService = innerService;
        _cache = cache;
    }

    public async Task<string> GetApiKeyAsync(CancellationToken cancellationToken = default)
    {
        var cachedToken = await _cache.GetStringAsync(CacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cachedToken))
        {
            return cachedToken;
        }

        var apiKey = await _innerService.GetApiKeyAsync(cancellationToken);

        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = CacheTtl
        };

        await _cache.SetStringAsync(CacheKey, apiKey, cacheOptions, cancellationToken);

        return apiKey;
    }
}
