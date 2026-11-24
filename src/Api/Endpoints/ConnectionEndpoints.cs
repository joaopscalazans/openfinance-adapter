using Application.Exceptions;
using Application.UseCases.Connection;

namespace Api.Endpoints;

public static class ConnectionEndpoints
{
    public static RouteGroupBuilder MapConnectionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/connections");

        group.MapPost("/init", InitiateConnectionAsync)
            .WithName("InitiateConnection");

        return group;
    }

    private static async Task<IResult> InitiateConnectionAsync(
        InitiateConnectionRequest request,
        IInitiateConnection initiateConnection,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await initiateConnection.Execute(request, cancellationToken);
            return Results.Json(response, statusCode: StatusCodes.Status201Created);
        }
        catch (ValidationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: exception.Message);
        }
    }
}
