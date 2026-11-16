using System.Net.Http.Json;
using Infrastructure.Exceptions;
using Infrastructure.Pluggy.Authentication.Models;
using Infrastructure.Pluggy.Options;
using Microsoft.Extensions.Options;

namespace Infrastructure.Providers.Pluggy.Authentication;

public class PluggyAuthService : IPluggyAuthService
{
    private readonly HttpClient _httpClient;
    private readonly PluggyOptions _options;

    public PluggyAuthService(HttpClient httpClient, IOptions<PluggyOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<string> GetApiKeyAsync()
    {
        var clientId = _options.ClientId;
        var clientSecret = _options.ClientSecret;
        try
        {
            var request = new PluggyAuthRequest
            {
                ClientId = clientId,
                ClientSecret = clientSecret,
            };

            var response = await _httpClient.PostAsJsonAsync("auth", request);

            if (!response.IsSuccessStatusCode)
            {
                throw new ProviderCommunicationException(
                    "Failed to authenticate with Pluggy.", response.StatusCode);
            }

            var authResponse = await response.Content.ReadFromJsonAsync<PluggyAuthResponse>();

            if (string.IsNullOrWhiteSpace(authResponse?.ApiKey))
            {
                throw new ProviderCommunicationException("Pluggy authentication returned an empty API key.",
                    response.StatusCode);
            }

            return authResponse.ApiKey;
        }
        catch (HttpRequestException ex)                                                                                                                        
        {                                                                                                                                                      
            throw new ProviderCommunicationException(                                                                                                          
                "Network failure communicating with Pluggy service.",                                                                                          
                ex.StatusCode,                                                                                                                                 
                ex);                                                                                                                                           
        }   
    }
}
