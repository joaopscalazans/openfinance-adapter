using System.Text.Json.Serialization;

namespace Infrastructure.Pluggy.Authentication.Models;

public class PluggyAuthRequest
{
    [JsonPropertyName("clientId")]
    public string ClientId { get; set; } = string.Empty;

    [JsonPropertyName("clientSecret")]
    public string ClientSecret { get; set; } = string.Empty;
}
