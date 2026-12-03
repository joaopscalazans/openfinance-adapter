using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Application.Abstractions.Providers;
using Infrastructure.Pluggy.Options;
using Microsoft.Extensions.Options;

namespace Infrastructure.Providers.Pluggy;

public sealed class PluggyWebhookSignatureValidator : IPluggyWebhookSignatureValidator
{
    private const long AllowedClockSkewSeconds = 5 * 60;
    private readonly PluggyOptions _options;
    private readonly TimeProvider _timeProvider;

    public PluggyWebhookSignatureValidator(IOptions<PluggyOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.WebhookSigningSecret);

    public bool IsConfiguredClient(string? clientId) =>
        !string.IsNullOrWhiteSpace(clientId) &&
        !string.IsNullOrWhiteSpace(_options.ClientId) &&
        string.Equals(clientId, _options.ClientId, StringComparison.Ordinal);

    public bool IsValidSignature(ReadOnlySpan<byte> rawBody, string? signatureHeader)
    {
        if (!IsConfigured ||
            !TryParseSignature(signatureHeader, out var timestamp, out var timestampText, out var suppliedSignature))
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (Math.Abs(now - timestamp) > AllowedClockSkewSeconds)
        {
            return false;
        }

        var timestampBytes = Encoding.UTF8.GetBytes(timestampText + ".");
        var signedPayload = new byte[timestampBytes.Length + rawBody.Length];
        timestampBytes.CopyTo(signedPayload, 0);
        rawBody.CopyTo(signedPayload.AsSpan(timestampBytes.Length));

        var expectedSignature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(_options.WebhookSigningSecret),
            signedPayload);
        return CryptographicOperations.FixedTimeEquals(expectedSignature, suppliedSignature);
    }

    private static bool TryParseSignature(
        string? header,
        out long timestamp,
        out string timestampText,
        out byte[] signature)
    {
        timestamp = 0;
        timestampText = string.Empty;
        signature = [];
        if (string.IsNullOrWhiteSpace(header))
        {
            return false;
        }

        string? timestampPart = null;
        string? signaturePart = null;
        foreach (var part in header.Split(',', StringSplitOptions.TrimEntries))
        {
            var separator = part.IndexOf('=');
            if (separator <= 0)
            {
                return false;
            }

            var key = part[..separator];
            var value = part[(separator + 1)..];
            if (key == "t" && timestampPart is null)
            {
                timestampPart = value;
            }
            else if (key == "v1" && signaturePart is null)
            {
                signaturePart = value;
            }
            else
            {
                return false;
            }
        }

        if (timestampPart is null ||
            timestampPart.Length is < 1 or > 12 ||
            timestampPart.Any(character => character is < '0' or > '9') ||
            !long.TryParse(timestampPart, NumberStyles.None, CultureInfo.InvariantCulture, out timestamp) ||
            signaturePart is null ||
            signaturePart.Length != 64 ||
            signaturePart.Any(character => !Uri.IsHexDigit(character) || char.IsUpper(character)))
        {
            return false;
        }

        timestampText = timestampPart;
        try
        {
            signature = Convert.FromHexString(signaturePart);
            return signature.Length == 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
