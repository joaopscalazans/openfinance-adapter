using System.Net;
using System.Text;

namespace Web.Services.Api;

public sealed class MockApiHttpMessageHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var path = request.RequestUri?.AbsolutePath.TrimEnd('/') ?? string.Empty;
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (request.Method == HttpMethod.Post &&
            segments.Length == 5 &&
            segments[0] == "api" &&
            segments[1] == "v1" &&
            segments[2] == "connection-sessions")
        {
            var sessionId = Uri.UnescapeDataString(segments[3]);
            var action = segments[4];

            return Task.FromResult(action switch
            {
                "access" => HandleAccess(sessionId),
                "complete" => JsonResponse(
                    HttpStatusCode.Accepted,
                    """{"status":"PENDING","message":"Connection details received. Awaiting activation."}"""),
                "close" => new HttpResponseMessage(HttpStatusCode.NoContent),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            });
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static HttpResponseMessage HandleAccess(string sessionId) =>
        sessionId switch
        {
            "expired" or "not-found" => new HttpResponseMessage(HttpStatusCode.NotFound),
            "consumed" => new HttpResponseMessage(HttpStatusCode.Conflict),
            "revoked" => new HttpResponseMessage(HttpStatusCode.Gone),
            "unavailable" => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            _ => JsonResponse(
                HttpStatusCode.OK,
                """{"connectToken":"mock-connect-token","expiresIn":1800}""")
        };

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
}
