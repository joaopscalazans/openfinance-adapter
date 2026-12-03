using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Abstractions.Providers;
using Application.Exceptions;
using Infrastructure.Exceptions;
using Infrastructure.Providers.Pluggy.Authentication;

namespace Infrastructure.Providers.Pluggy;

public sealed class PluggyConnectionProvider : IConnectionProvider
{
    private readonly HttpClient _httpClient;
    private readonly IPluggyAuthService _authService;

    public PluggyConnectionProvider(HttpClient httpClient, IPluggyAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task<string> CreateConnectTokenAsync(
        string clientUserId,
        string? oauthRedirectUri = null,
        CancellationToken cancellationToken = default)
    {
        var apiKey = await GetApiKeyAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, "connect_token")
        {
            Content = JsonContent.Create(new CreateConnectTokenRequest(
                new ConnectTokenOptions(clientUserId, oauthRedirectUri)))
        };
        request.Headers.Add("X-API-KEY", apiKey);

        var response = await SendAsync(request, cancellationToken);
        using (response)
        {
            var token = await ReadResponseAsync<ConnectTokenResponse>(response, cancellationToken);
            if (string.IsNullOrWhiteSpace(token.AccessToken))
            {
                throw new ProviderUnavailableException("Pluggy returned an empty Connect Token.");
            }

            return token.AccessToken;
        }
    }

    public async Task<ProviderItem?> GetItemAsync(
        string itemId,
        CancellationToken cancellationToken = default)
    {
        var apiKey = await GetApiKeyAsync(cancellationToken);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"items/{Uri.EscapeDataString(itemId)}");
        request.Headers.Add("X-API-KEY", apiKey);

        var response = await SendAsync(request, cancellationToken);
        using (response)
        {
            var item = await ReadResponseAsync<PluggyItemResponse>(response, cancellationToken);
            if (item.Connector is null ||
                string.IsNullOrWhiteSpace(item.Id) ||
                string.IsNullOrWhiteSpace(item.Status) ||
                string.IsNullOrWhiteSpace(item.ExecutionStatus))
            {
                throw new ProviderUnavailableException("Pluggy returned an incomplete Item.");
            }

            return new ProviderItem(
                item.Id,
                item.Connector.Id,
                item.Connector.Name,
                item.Status,
                item.ExecutionStatus);
        }
    }

    private async Task<string> GetApiKeyAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _authService.GetApiKeyAsync(cancellationToken);
        }
        catch (ProviderCommunicationException exception)
        {
            throw new ProviderUnavailableException("Pluggy authentication failed.", exception);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = response.StatusCode;
                response.Dispose();
                throw new ProviderUnavailableException(
                    $"Pluggy returned HTTP {(int)statusCode}.");
            }

            return response;
        }
        catch (HttpRequestException exception)
        {
            throw new ProviderUnavailableException("Network failure communicating with Pluggy.", exception);
        }
    }

    private static async Task<T> ReadResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken)
                   ?? throw new ProviderUnavailableException("Pluggy returned an empty response.");
        }
        catch (JsonException exception)
        {
            throw new ProviderUnavailableException("Pluggy returned an invalid response.", exception);
        }
    }

    private sealed record CreateConnectTokenRequest(
        [property: JsonPropertyName("options")] ConnectTokenOptions Options);

    private sealed record ConnectTokenOptions(
        [property: JsonPropertyName("clientUserId")] string ClientUserId,
        [property: JsonPropertyName("oauthRedirectUri")]
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? OauthRedirectUri);

    private sealed record ConnectTokenResponse(
        [property: JsonPropertyName("accessToken")] string AccessToken);

    private sealed class PluggyItemResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("connector")]
        public PluggyConnectorResponse? Connector { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("executionStatus")]
        public string ExecutionStatus { get; set; } = string.Empty;
    }

    private sealed class PluggyConnectorResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
