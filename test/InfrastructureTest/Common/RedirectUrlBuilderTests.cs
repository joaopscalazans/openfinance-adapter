using Infrastructure.Common;

namespace InfrastructureTest.Common;

public class RedirectUrlBuilderTests
{
    [Theory]
    [InlineData("https://connect.example.com", "https://connect.example.com/session/session-123")]
    [InlineData("https://connect.example.com/", "https://connect.example.com/session/session-123")]
    [InlineData("https://example.com/connect/", "https://example.com/connect/session/session-123")]
    public void Build_ShouldAppendSessionPath(string baseUrl, string expectedUrl)
    {
        var builder = new RedirectUrlBuilder(baseUrl);

        var result = builder.Build("session-123");

        Assert.Equal(expectedUrl, result);
    }

    [Fact]
    public void Build_ShouldEscapeSessionId()
    {
        var builder = new RedirectUrlBuilder("https://connect.example.com");

        var result = builder.Build("session/id with space");

        Assert.Equal("https://connect.example.com/session/session%2Fid%20with%20space", result);
    }

    [Theory]
    [InlineData("relative/path")]
    [InlineData("ftp://connect.example.com")]
    [InlineData("https://connect.example.com?mode=1")]
    [InlineData("https://connect.example.com#section")]
    public void Constructor_WhenBaseUrlIsInvalid_ShouldThrowArgumentException(string baseUrl)
    {
        Assert.Throws<ArgumentException>(() => new RedirectUrlBuilder(baseUrl));
    }

    [Fact]
    public void Build_WhenSessionIdIsEmpty_ShouldThrowArgumentException()
    {
        var builder = new RedirectUrlBuilder("https://connect.example.com");

        Assert.Throws<ArgumentException>(() => builder.Build(" "));
    }
}
