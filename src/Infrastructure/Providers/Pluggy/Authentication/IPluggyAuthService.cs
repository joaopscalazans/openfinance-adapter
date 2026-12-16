namespace Infrastructure.Providers.Pluggy.Authentication;

public interface IPluggyAuthService
{
    Task<string> GetApiKeyAsync(CancellationToken cancellationToken = default);
}
