using System.Net;
using Application.Exceptions;
using Infrastructure.Providers.Pluggy;
using Infrastructure.Providers.Pluggy.Authentication;

namespace ApplicationTest.UseCases.Transactions;

public sealed class PluggyTransactionsTests
{
    [Fact]
    public async Task GetTransactionsAsync_MapsResultsAndBuildsCursorRequest()
    {
        var handler = new QueueHttpMessageHandler(
            JsonResponse("""
                {
                  "results": [{
                    "id": "transaction-1",
                    "description": "Market payment",
                    "amount": -154.30,
                    "currencyCode": "BRL",
                    "date": "2026-11-09T14:30:00Z",
                    "paymentData": { "paymentMethod": "PIX" },
                    "category": "Food"
                  }],
                  "next": "?accountId=a658c848-e475-457b-8565-d1fffba127c4&after=next%2Bcursor"
                }
                """));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        var page = await provider.GetTransactionsAsync(
            "a658c848-e475-457b-8565-d1fffba127c4",
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 10),
            "previous+cursor");

        var transaction = Assert.Single(page.Transactions);
        Assert.Equal("transaction-1", transaction.Id);
        Assert.Equal("Market payment", transaction.Description);
        Assert.Equal(-154.30m, transaction.Amount);
        Assert.Equal("BRL", transaction.CurrencyCode);
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 14, 30, 0, TimeSpan.Zero), transaction.Date);
        Assert.Equal("PIX", transaction.PaymentMethod);
        Assert.Equal("Food", transaction.Category);
        Assert.Equal("next+cursor", page.NextCursor);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("test-api-key", request.ApiKey);
        Assert.Contains("/v2/transactions?", request.Uri!.AbsolutePath + request.Uri.Query);
        Assert.Contains("accountId=a658c848-e475-457b-8565-d1fffba127c4", request.Uri.Query);
        Assert.Contains("dateFrom=2026-11-01", request.Uri.Query);
        Assert.Contains("dateTo=2026-11-10", request.Uri.Query);
        Assert.Contains("after=previous%2Bcursor", request.Uri.Query);
    }

    [Fact]
    public async Task GetTransactionsAsync_WhenOptionalFieldsAreMissing_ReturnsNullFields()
    {
        var handler = new QueueHttpMessageHandler(
            JsonResponse("""
                {
                  "results": [{
                    "id": "transaction-1",
                    "description": "Cash withdrawal",
                    "amount": -50,
                    "currencyCode": "BRL",
                    "date": "2026-11-09T00:00:00Z"
                  }],
                  "next": null
                }
                """));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        var page = await provider.GetTransactionsAsync(
            "a658c848-e475-457b-8565-d1fffba127c4",
            null,
            null,
            null);

        var transaction = Assert.Single(page.Transactions);
        Assert.Null(transaction.PaymentMethod);
        Assert.Null(transaction.Category);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task GetTransactionsAsync_WhenPluggyAccountIsMissing_ThrowsNotFound()
    {
        var handler = new QueueHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.NotFound));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        await Assert.ThrowsAsync<ProviderResourceNotFoundException>(() =>
            provider.GetTransactionsAsync("a658c848-e475-457b-8565-d1fffba127c4", null, null, null));
    }

    [Fact]
    public async Task GetTransactionsAsync_WhenPluggyRejectsTheQuery_ThrowsRequestRejected()
    {
        var handler = new QueueHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.BadRequest));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        var exception = await Assert.ThrowsAsync<ProviderRequestRejectedException>(() =>
            provider.GetTransactionsAsync("a658c848-e475-457b-8565-d1fffba127c4", null, null, null));

        Assert.Contains("Verify the account UUID", exception.Message);
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

    private sealed class FakePluggyAuthService : IPluggyAuthService
    {
        public Task<string> GetApiKeyAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult("test-api-key");
    }

    private sealed class QueueHttpMessageHandler(params HttpResponseMessage[] responses)
        : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);

        public List<(Uri? Uri, string? ApiKey)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri, request.Headers.GetValues("X-API-KEY").Single()));
            return Task.FromResult(_responses.Dequeue());
        }
    }
}
