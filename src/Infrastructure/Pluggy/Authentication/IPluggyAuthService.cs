namespace Infrastructure.Pluggy.Authentication;

public interface IPluggyAuthService
{
    Task<string> GetApiKeyAsync();
}
