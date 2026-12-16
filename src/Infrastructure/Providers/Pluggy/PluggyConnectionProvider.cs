using System.Net.Http.Json;
using System.Net;
using System.Globalization;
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

        var response = await SendAsync(request, cancellationToken, allowNotFound: true);
        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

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

    public async Task<IReadOnlyList<ProviderAccount>> GetAccountsAsync(
        string itemId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            throw new ArgumentException("Item ID cannot be empty.", nameof(itemId));
        }

        var apiKey = await GetApiKeyAsync(cancellationToken);
        var accounts = new List<ProviderAccount>();
        var page = 1;
        var totalPages = 1;

        do
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"accounts?itemId={Uri.EscapeDataString(itemId)}&pageSize=500&page={page}");
            request.Headers.Add("X-API-KEY", apiKey);

            var response = await SendAsync(request, cancellationToken);
            using (response)
            {
                var accountPage = await ReadResponseAsync<PluggyAccountPageResponse>(
                    response,
                    cancellationToken);
                if (accountPage.Results is null ||
                    accountPage.TotalPages < 0 ||
                    (accountPage.TotalPages == 0 && accountPage.Results.Count > 0))
                {
                    throw new ProviderUnavailableException("Pluggy returned an incomplete accounts response.");
                }

                totalPages = accountPage.TotalPages;
                if (totalPages == 0)
                {
                    break;
                }

                foreach (var account in accountPage.Results)
                {
                    if (string.IsNullOrWhiteSpace(account.Id) ||
                        string.IsNullOrWhiteSpace(account.Name) ||
                        string.IsNullOrWhiteSpace(account.Type) ||
                        string.IsNullOrWhiteSpace(account.Subtype) ||
                        account.Balance is null ||
                        string.IsNullOrWhiteSpace(account.CurrencyCode))
                    {
                        throw new ProviderUnavailableException("Pluggy returned an incomplete account.");
                    }

                    accounts.Add(new ProviderAccount(
                        account.Id,
                        account.Name,
                        account.Type,
                        account.Subtype,
                        account.Balance.Value,
                        account.CurrencyCode,
                        account.Number));
                }
            }

            page++;
        } while (page <= totalPages);

        return accounts;
    }

    public async Task<ProviderTransactionPage> GetTransactionsAsync(
        string accountId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new ArgumentException("Account ID cannot be empty.", nameof(accountId));
        }

        var query = $"v2/transactions?accountId={Uri.EscapeDataString(accountId)}";
        if (fromDate.HasValue)
        {
            query += $"&dateFrom={fromDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        }

        if (toDate.HasValue)
        {
            query += $"&dateTo={toDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        }

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            query += $"&after={Uri.EscapeDataString(cursor)}";
        }

        var apiKey = await GetApiKeyAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, query);
        request.Headers.Add("X-API-KEY", apiKey);

        var response = await SendAsync(
            request,
            cancellationToken,
            allowNotFound: true,
            allowBadRequest: true);
        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new ProviderResourceNotFoundException("Pluggy account was not found.");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                throw new ProviderRequestRejectedException(
                    "Pluggy rejected the transaction query. Verify the account UUID, date filters, and cursor.");
            }

            var transactionPage = await ReadResponseAsync<PluggyTransactionPageResponse>(
                response,
                cancellationToken);
            if (transactionPage.Results is null)
            {
                throw new ProviderUnavailableException("Pluggy returned an incomplete transactions response.");
            }

            var transactions = new List<ProviderTransaction>(transactionPage.Results.Count);
            foreach (var transaction in transactionPage.Results)
            {
                if (string.IsNullOrWhiteSpace(transaction.Id) ||
                    string.IsNullOrWhiteSpace(transaction.Description) ||
                    transaction.Amount is null ||
                    string.IsNullOrWhiteSpace(transaction.CurrencyCode) ||
                    transaction.Date is null)
                {
                    throw new ProviderUnavailableException("Pluggy returned an incomplete transaction.");
                }

                transactions.Add(new ProviderTransaction(
                    transaction.Id,
                    transaction.Description,
                    transaction.Amount.Value,
                    transaction.CurrencyCode,
                    transaction.Date.Value,
                    transaction.PaymentData?.PaymentMethod,
                    transaction.Category));
            }

            return new ProviderTransactionPage(
                transactions,
                GetAfterCursor(transactionPage.Next));
        }
    }

    private static string? GetAfterCursor(string? next)
    {
        if (string.IsNullOrWhiteSpace(next))
        {
            return null;
        }

        var queryIndex = next.IndexOf('?');
        var query = queryIndex >= 0 ? next[(queryIndex + 1)..] : next;
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separatorIndex = pair.IndexOf('=');
            if (separatorIndex < 0)
            {
                continue;
            }

            var name = WebUtility.UrlDecode(pair[..separatorIndex]);
            if (string.Equals(name, "after", StringComparison.Ordinal))
            {
                var cursor = WebUtility.UrlDecode(pair[(separatorIndex + 1)..]);
                return string.IsNullOrWhiteSpace(cursor)
                    ? throw new ProviderUnavailableException("Pluggy returned an invalid transaction cursor.")
                    : cursor;
            }
        }

        throw new ProviderUnavailableException("Pluggy returned an invalid transaction cursor.");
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
        CancellationToken cancellationToken,
        bool allowNotFound = false,
        bool allowBadRequest = false)
    {
        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode &&
                !(allowNotFound && response.StatusCode == HttpStatusCode.NotFound) &&
                !(allowBadRequest && response.StatusCode == HttpStatusCode.BadRequest))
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

    private sealed class PluggyAccountPageResponse
    {
        [JsonPropertyName("totalPages")]
        public int TotalPages { get; set; }

        [JsonPropertyName("results")]
        public List<PluggyAccountResponse>? Results { get; set; }
    }

    private sealed class PluggyAccountResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("subtype")]
        public string Subtype { get; set; } = string.Empty;

        [JsonPropertyName("number")]
        public string? Number { get; set; }

        [JsonPropertyName("balance")]
        public decimal? Balance { get; set; }

        [JsonPropertyName("currencyCode")]
        public string CurrencyCode { get; set; } = string.Empty;
    }

    private sealed class PluggyTransactionPageResponse
    {
        [JsonPropertyName("results")]
        public List<PluggyTransactionResponse>? Results { get; set; }

        [JsonPropertyName("next")]
        public string? Next { get; set; }
    }

    private sealed class PluggyTransactionResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal? Amount { get; set; }

        [JsonPropertyName("currencyCode")]
        public string CurrencyCode { get; set; } = string.Empty;

        [JsonPropertyName("date")]
        public DateTimeOffset? Date { get; set; }

        [JsonPropertyName("category")]
        public string? Category { get; set; }

        [JsonPropertyName("paymentData")]
        public PluggyPaymentDataResponse? PaymentData { get; set; }
    }

    private sealed class PluggyPaymentDataResponse
    {
        [JsonPropertyName("paymentMethod")]
        public string? PaymentMethod { get; set; }
    }
}
