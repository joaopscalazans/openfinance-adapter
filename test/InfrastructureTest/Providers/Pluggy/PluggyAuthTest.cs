using System.Net;
using System.Net.Http.Json;
using Infrastructure.Exceptions;
using Infrastructure.Pluggy.Authentication.Models;
using Infrastructure.Pluggy.Options;
using Infrastructure.Providers.Pluggy.Authentication;
using InfrastructureTest.Helpers;
using Microsoft.Extensions.Options;

namespace InfrastructureTest.Providers.Pluggy;

public class PluggyAuthTest
{
    private readonly PluggyOptions _defaultOptions = new()
    {
        ClientId = "test-client-id",
        ClientSecret = "test-client-secret",
        BaseUrl = "https://api.pluggy.ai/",
    };

    private static (PluggyAuthService service, MockHttpMessageHandler handler) CreateService(
        PluggyOptions mockOptions,
        HttpResponseMessage mockResponse)
    {
        var handler = new MockHttpMessageHandler(mockResponse);
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(mockOptions.BaseUrl)
        };
        var options = Options.Create(mockOptions);
        var service = new PluggyAuthService(httpClient, options);
        return (service, handler);
    }

    private static (PluggyAuthService service, MockHttpMessageHandler handler) CreateServiceWithException(
        PluggyOptions mockOptions,
        Exception exceptionToThrow)
    {
        var handler = new MockHttpMessageHandler(exceptionToThrow);
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(mockOptions.BaseUrl)
        };
        var options = Options.Create(mockOptions);
        var service = new PluggyAuthService(httpClient, options);
        return (service, handler);
    }

    [Fact]
    public async Task GetApiKeyAsync_WhenResponseIsSuccessful_ShouldReturnApiKey()
    {
     
        var expectedApiKey = "test-api-key";
        var payload = new PluggyAuthResponse
        {
            ApiKey = expectedApiKey
        };
        var mockResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload)
        };

        var (service, handler) = CreateService(_defaultOptions, mockResponse);

     
        var result = await service.GetApiKeyAsync();

 
        Assert.Equal(expectedApiKey, result);
        Assert.Equal(HttpMethod.Post, handler.LastRequest?.Method);
        Assert.Equal("/auth", handler.LastRequest?.RequestUri?.AbsolutePath);

        var requestBody = await handler.LastRequest!.Content!.ReadFromJsonAsync<PluggyAuthRequest>();
        Assert.NotNull(requestBody);
        Assert.Equal(_defaultOptions.ClientId, requestBody.ClientId);
        Assert.Equal(_defaultOptions.ClientSecret, requestBody.ClientSecret);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetApiKeyAsync_WhenHttpFails_ShouldThrowProviderCommunicationException(HttpStatusCode statusCode)
    {
        // Arrange
        var mockResponse = new HttpResponseMessage(statusCode);
        var (service, _) = CreateService(_defaultOptions, mockResponse);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProviderCommunicationException>(
            () => service.GetApiKeyAsync()
        );

        Assert.Equal(statusCode, exception.StatusCode);
        Assert.Equal("Failed to authenticate with Pluggy.", exception.Message);
    }

    [Fact]
    public async Task GetApiKeyAsync_WhenApiKeyIsEmpty_ShouldThrowProviderCommunicationException()
    {
        // Arrange
        var payload = new PluggyAuthResponse { ApiKey = string.Empty };
        var mockResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload)
        };
        var (service, _) = CreateService(_defaultOptions, mockResponse);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProviderCommunicationException>(
            () => service.GetApiKeyAsync()
        );

        Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
        Assert.Equal("Pluggy authentication returned an empty API key.", exception.Message);
    }

    [Fact]
    public async Task GetApiKeyAsync_WhenNetworkFails_ShouldThrowProviderCommunicationExceptionWithInnerException()
    {
        // Arrange
        var networkException = new HttpRequestException("Connection refused");
        var (service, _) = CreateServiceWithException(_defaultOptions, networkException);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProviderCommunicationException>(
            () => service.GetApiKeyAsync()
        );

        Assert.Equal("Network failure communicating with Pluggy service.", exception.Message);
        Assert.Same(networkException, exception.InnerException);
    }
}
