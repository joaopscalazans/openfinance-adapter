using Application.Abstractions.Common;

namespace ApplicationTest.Helpers;

public class FakeRedirectUrlBuilder : IRedirectUrlBuilder
{
    private readonly string _baseUrl;

    public FakeRedirectUrlBuilder(string baseUrl = "https://connect.example.com/session")
    {
        _baseUrl = baseUrl;
    }

    public string Build(string sessionId) => $"{_baseUrl}/{sessionId}";
}
