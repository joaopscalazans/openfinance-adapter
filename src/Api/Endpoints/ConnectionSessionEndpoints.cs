using Application.Exceptions;
using Application.UseCases.Connection;
using Domain.Exceptions;
using Infrastructure.Pluggy.Options;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

public static class ConnectionSessionEndpoints
{
    public static RouteGroupBuilder MapConnectionSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/connection-sessions");

        group.MapPost("/{sessionId}/access", AccessAsync)
            .WithName("AccessConnectionSession");
        group.MapPost("/{sessionId}/complete", CompleteAsync)
            .WithName("CompleteConnectionSession");
        group.MapPost("/{sessionId}/close", CloseAsync)
            .WithName("CloseConnectionSession");

        return group;
    }

    private static async Task<IResult> AccessAsync(
        string sessionId,
        AccessConnectionHttpRequest? request,
        IAccessConnectionSession accessConnectionSession,
        IOptions<PluggyOptions> pluggyOptions,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await accessConnectionSession.Execute(
                sessionId,
                request?.OauthRedirectUri,
                cancellationToken);
            return Results.Ok(new AccessConnectionHttpResponse(
                response.ConnectToken,
                response.ExpiresIn,
                pluggyOptions.Value.Sandbox));
        }
        catch (ConnectionSessionNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Session not found", detail: exception.Message);
        }
        catch (ConnectionSessionConsumedException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Session already consumed", detail: exception.Message);
        }
        catch (ConnectionSessionRevokedException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status410Gone, title: "Session revoked", detail: exception.Message);
        }
        catch (ProviderUnavailableException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Provider unavailable", detail: exception.Message);
        }
    }

    private static async Task<IResult> CompleteAsync(
        string sessionId,
        CompleteConnectionHttpRequest request,
        ICompleteConnection completeConnection,
        CancellationToken cancellationToken)
    {
        try
        {
            using var processingDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            processingDeadline.CancelAfter(TimeSpan.FromSeconds(8));
            var result = await completeConnection.Execute(
                sessionId,
                new CompleteConnectionRequest(
                    request.Provider,
                    request.InstitutionId,
                    request.InstitutionName,
                    request.ExternalId),
                processingDeadline.Token);

            var response = result.AlreadyRegistered
                ? new CompleteConnectionHttpResponse("ACTIVE", "Connection is already active.")
                : new CompleteConnectionHttpResponse("ACTIVE", "Connection activated successfully.");
            return Results.Json(
                response,
                statusCode: result.AlreadyRegistered
                    ? StatusCodes.Status200OK
                    : StatusCodes.Status200OK);
        }
        catch (ValidationException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: exception.Message);
        }
        catch (ConnectionSessionNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Session not found", detail: exception.Message);
        }
        catch (ConnectionSessionRevokedException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status410Gone, title: "Session revoked", detail: exception.Message);
        }
        catch (ConnectionConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Connection conflict", detail: exception.Message);
        }
        catch (ProviderUnavailableException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Provider unavailable", detail: exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Provider request timed out.");
        }
    }

    private static async Task<IResult> CloseAsync(
        string sessionId,
        ICloseConnection closeConnection,
        CancellationToken cancellationToken)
    {
        try
        {
            await closeConnection.Execute(sessionId, cancellationToken);
            return Results.NoContent();
        }
        catch (ConnectionSessionNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Session not found", detail: exception.Message);
        }
        catch (ConnectionSessionRevokedException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status410Gone, title: "Session revoked", detail: exception.Message);
        }
        catch (ConnectionConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Connection conflict", detail: exception.Message);
        }
    }

    public sealed record CompleteConnectionHttpRequest(
        string Provider,
        string InstitutionId,
        string InstitutionName,
        string ExternalId);

    public sealed record AccessConnectionHttpRequest(string? OauthRedirectUri);

    public sealed record AccessConnectionHttpResponse(
        string ConnectToken,
        int ExpiresIn,
        bool IncludeSandbox);

    public sealed record CompleteConnectionHttpResponse(string Status, string Message);
}
