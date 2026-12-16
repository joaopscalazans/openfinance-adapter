using System.Net;
using System.Net.Http.Json;

namespace Web.Services.Api;

public sealed class ApiClient(HttpClient httpClient)
{
    public async Task<AccessConnectionSessionResponse> AccessAsync(
        string sessionId,
        string? oauthRedirectUri = null,
        CancellationToken cancellationToken = default)
    {
        var body = string.IsNullOrWhiteSpace(oauthRedirectUri)
            ? null
            : new AccessConnectionSessionRequest(oauthRedirectUri);
        using var response = await PostAsync(
            $"api/v1/connection-sessions/{Uri.EscapeDataString(sessionId)}/access",
            body,
            cancellationToken);
        return await response.Content.ReadFromJsonAsync<AccessConnectionSessionResponse>(cancellationToken)
            ?? throw new ApiClientException("The API returned an empty access response.", null);
    }

    public async Task<CompleteConnectionSessionResponse> CompleteAsync(
        string sessionId,
        CompleteConnectionSessionRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await PostAsync(
            $"api/v1/connection-sessions/{Uri.EscapeDataString(sessionId)}/complete",
            request,
            cancellationToken);
        return await response.Content.ReadFromJsonAsync<CompleteConnectionSessionResponse>(cancellationToken)
            ?? throw new ApiClientException("The API returned an empty completion response.", null);
    }

    public async Task CloseAsync(string sessionId, CancellationToken cancellationToken)
    {
        using var response = await PostAsync(
            $"api/v1/connection-sessions/{Uri.EscapeDataString(sessionId)}/close",
            null,
            cancellationToken);
    }

    private async Task<HttpResponseMessage> PostAsync(
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        var statusCode = response.StatusCode;
        response.Dispose();
        throw new ApiClientException("The API returned an unsuccessful response.", statusCode);
    }
}

public sealed class ApiClientException(string message, HttpStatusCode? statusCode)
    : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}

public sealed record AccessConnectionSessionRequest(string? OauthRedirectUri);

public sealed record AccessConnectionSessionResponse(
    string ConnectToken,
    int ExpiresIn,
    bool IncludeSandbox);

public sealed record CompleteConnectionSessionRequest(
    string Provider,
    string InstitutionId,
    string InstitutionName,
    string ExternalId);

public sealed record CompleteConnectionSessionResponse(string Status, string Message);
