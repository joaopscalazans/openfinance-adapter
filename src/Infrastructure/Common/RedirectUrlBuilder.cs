using Application.Abstractions.Common;

namespace Infrastructure.Common;

public sealed class RedirectUrlBuilder : IRedirectUrlBuilder
{
    private readonly Uri _baseUri;

    public RedirectUrlBuilder(string baseUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(uri.Host)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new ArgumentException(
                "The redirect base URL must be an absolute HTTP or HTTPS URL without a query or fragment.",
                nameof(baseUrl));
        }

        _baseUri = new Uri(uri.AbsoluteUri.TrimEnd('/') + "/", UriKind.Absolute);
    }

    public string Build(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        return new Uri(_baseUri, $"session/{Uri.EscapeDataString(sessionId)}").AbsoluteUri;
    }
}
