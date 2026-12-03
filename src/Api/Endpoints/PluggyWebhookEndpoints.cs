using System.Text.Json;
using Application.Abstractions.Providers;
using Application.Exceptions;
using Application.UseCases.Connection;

namespace Api.Endpoints;

public static class PluggyWebhookEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static RouteGroupBuilder MapPluggyWebhookEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/webhooks/pluggy");
        group.MapPost("", ReceiveAsync)
            .WithName("ReceivePluggyWebhook");
        return group;
    }

    private static async Task<IResult> ReceiveAsync(
        HttpRequest request,
        IPluggyWebhookSignatureValidator signatureValidator,
        IProcessPluggyItemLoginSucceeded processItemLoginSucceeded,
        CancellationToken cancellationToken)
    {
        if (!signatureValidator.IsConfigured)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Webhook verification is not configured.");
        }

        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, cancellationToken);
        var rawBody = buffer.ToArray();
        if (!signatureValidator.IsValidSignature(rawBody, request.Headers["X-Pluggy-Signature"].ToString()))
        {
            return Results.Unauthorized();
        }

        PluggyWebhookPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PluggyWebhookPayload>(rawBody, JsonOptions);
        }
        catch (JsonException)
        {
            return Results.BadRequest();
        }

        if (payload is null ||
            string.IsNullOrWhiteSpace(payload.EventId) ||
            string.IsNullOrWhiteSpace(payload.Event))
        {
            return Results.Ok();
        }

        if (!signatureValidator.IsConfiguredClient(payload.ClientId))
        {
            return Results.Ok();
        }

        if (!string.Equals(payload.Event, "item/login_succeeded", StringComparison.Ordinal))
        {
            return Results.Ok();
        }

        if (string.IsNullOrWhiteSpace(payload.ItemId) ||
            string.IsNullOrWhiteSpace(payload.ClientUserId))
        {
            return Results.Ok();
        }

        using var processingDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        processingDeadline.CancelAfter(TimeSpan.FromSeconds(8));

        try
        {
            await processItemLoginSucceeded.Execute(
                new PluggyItemLoginSucceededEvent(payload.EventId, payload.ItemId, payload.ClientUserId),
                processingDeadline.Token);
            return Results.Ok();
        }
        catch (ProviderUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Provider temporarily unavailable",
                detail: exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Webhook processing timed out.");
        }
    }

    private sealed record PluggyWebhookPayload(
        string? Event,
        string? EventId,
        string? ClientId,
        string? ItemId,
        string? ClientUserId);
}
