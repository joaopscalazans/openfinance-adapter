namespace Application.Abstractions.Providers;

public interface IConnectionProvider
{
    Task<string> CreateConnectTokenAsync(
        string clientUserId,
        string? oauthRedirectUri = null,
        CancellationToken cancellationToken = default);
    Task<ProviderItem?> GetItemAsync(string itemId, CancellationToken cancellationToken = default);
}

public sealed record ProviderItem(
    string Id,
    int ConnectorId,
    string? ConnectorName,
    string Status,
    string ExecutionStatus);

public interface IPluggyWebhookSignatureValidator
{
    bool IsConfigured { get; }
    bool IsValidSignature(ReadOnlySpan<byte> rawBody, string? signatureHeader);
    bool IsConfiguredClient(string? clientId);
}
