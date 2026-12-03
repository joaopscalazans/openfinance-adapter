namespace Infrastructure.Pluggy.Options;

public class PluggyOptions
{
    public const string SectionName = "Pluggy";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string WebhookSigningSecret { get; set; } = string.Empty;

    /// <summary>
    /// Quando true, exibe os conectores Sandbox da Pluggy no widget.
    /// </summary>
    public bool Sandbox { get; set; } = false;
}
