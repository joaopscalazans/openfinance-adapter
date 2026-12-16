using System.Net;
using Application.Exceptions;
using Infrastructure.Providers.Pluggy;
using Infrastructure.Providers.Pluggy.Authentication;

namespace ApplicationTest.UseCases.Connection;

public sealed class PluggyAccountsTests
{
    [Fact]
    public async Task GetAccountsAsync_ReadsAllPagesAndMapsPluggyFields()
    {
        var handler = new QueueHttpMessageHandler(
            JsonResponse("""
                {
                  "totalPages": 2,
                  "results": [{
                    "id": "account-1",
                    "name": "Checking",
                    "type": "BANK",
                    "subtype": "CHECKING_ACCOUNT",
                    "number": "12345-6",
                    "balance": 2500.75,
                    "currencyCode": "BRL"
                  }]
                }
                """),
            JsonResponse("""
                {
                  "totalPages": 2,
                  "results": [{
                    "id": "account-2",
                    "name": "Savings",
                    "type": "BANK",
                    "subtype": "SAVINGS_ACCOUNT",
                    "number": "23456-7",
                    "balance": 100.25,
                    "currencyCode": "BRL"
                  }]
                }
                """));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        var accounts = await provider.GetAccountsAsync("pluggy-item-123");

        Assert.Equal(2, accounts.Count);
        Assert.Equal("account-1", accounts[0].Id);
        Assert.Equal(2500.75m, accounts[0].Balance);
        Assert.Equal("12345-6", accounts[0].Number);
        Assert.Equal("account-2", accounts[1].Id);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("itemId=pluggy-item-123", handler.Requests[0].Uri!.Query);
        Assert.Contains("page=1", handler.Requests[0].Uri!.Query);
        Assert.Contains("page=2", handler.Requests[1].Uri!.Query);
        Assert.Equal("test-api-key", handler.Requests[0].ApiKey);
    }

    [Fact]
    public async Task GetAccountsAsync_WhenPluggyReturnsAnError_ThrowsProviderUnavailable()
    {
        var handler = new QueueHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        await Assert.ThrowsAsync<ProviderUnavailableException>(
            () => provider.GetAccountsAsync("pluggy-item-123"));
    }

    [Fact]
    public async Task GetAccountsAsync_WhenItemHasNoAccounts_ReturnsAnEmptyList()
    {
        var handler = new QueueHttpMessageHandler(
            JsonResponse("""{"totalPages":0,"results":[]}"""));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var provider = new PluggyConnectionProvider(httpClient, new FakePluggyAuthService());

        var accounts = await provider.GetAccountsAsync("pluggy-item-123");

        Assert.Empty(accounts);
        Assert.Single(handler.Requests);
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
