using System.Net.Http.Json;
using Infrastructure.Pluggy.Authentication.Models;
using Infrastructure.Pluggy.Options;
using Microsoft.Extensions.Options;

namespace Infrastructure.Pluggy.Authentication;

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
        var clientId = _options.ClientId?.Trim().Trim('"', '\'') ?? string.Empty;
        var clientSecret = _options.ClientSecret?.Trim().Trim('"', '\'') ?? string.Empty;

        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "Pluggy ClientId não foi configurado ou está vazio. Verifique se a variável Pluggy__ClientId está definida no seu ambiente/.env.");
        }

        if (!Guid.TryParse(clientId, out _))
        {
            throw new InvalidOperationException(
                $"Pluggy ClientId configurado ('{clientId.Substring(0, Math.Min(4, clientId.Length))}...') não é um UUID válido (comprimento: {clientId.Length}). Verifique se não há caracteres extras ou se o nome da chave está correto.");
        }

        var request = new PluggyAuthRequest
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
        };

        var response = await _httpClient.PostAsJsonAsync("/auth", request);
        
        if (!response.IsSuccessStatusCode)                                                                                                                     
        {                                                                                                                                                      
            var errorBody = await response.Content.ReadAsStringAsync();                                                                                        
            throw new HttpRequestException(                                                                                                                    
                $"Pluggy authentication failed with status {response.StatusCode}: {errorBody}");                                                               
        }  

        var authResponse = await response.Content.ReadFromJsonAsync<PluggyAuthResponse>();

        if (string.IsNullOrWhiteSpace(authResponse?.ApiKey))
        {
            throw new InvalidOperationException("Failed to retrieve Pluggy API Key: empty or invalid response.");
        }

        return authResponse.ApiKey;
    }
}
