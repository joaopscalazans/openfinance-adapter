namespace Application.UseCases.Connection;

public interface IAccessConnectionSession
{
    Task<AccessConnectionSessionResponse> Execute(
        string sessionId,
        string? oauthRedirectUri = null,
        CancellationToken cancellationToken = default);
}

public sealed record AccessConnectionSessionResponse(string ConnectToken, int ExpiresIn);
