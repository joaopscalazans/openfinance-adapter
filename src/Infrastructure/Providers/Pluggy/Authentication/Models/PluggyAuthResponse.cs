using System.Text.Json.Serialization;

namespace Infrastructure.Pluggy.Authentication.Models;

public class PluggyAuthResponse
{
    [JsonPropertyName("apiKey")]
    public string ApiKey { get; set; } = string.Empty;
}
