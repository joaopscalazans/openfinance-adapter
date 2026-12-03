using Application.Exceptions;
using Application.UseCases.Connection;

namespace Api.Endpoints;

public static class AccountEndpoints
{
    public static RouteGroupBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/connections");

        group.MapGet("/{connectionId:guid}/accounts", ListConnectionAccountsAsync)
            .WithName("ListConnectionAccounts");

        return group;
    }

    private static async Task<IResult> ListConnectionAccountsAsync(
        Guid connectionId,
        IListConnectionAccounts listConnectionAccounts,
        CancellationToken cancellationToken)
    {
        try
        {
            using var processingDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            processingDeadline.CancelAfter(TimeSpan.FromSeconds(8));
            var response = await listConnectionAccounts.Execute(
                connectionId,
                processingDeadline.Token);
            return Results.Ok(response);
        }
        catch (ConnectionNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Connection not found",
                detail: exception.Message);
        }
        catch (ConnectionConflictException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Connection is not active",
                detail: exception.Message);
        }
        catch (ProviderUnavailableException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Provider unavailable",
                detail: exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Provider request timed out.");
        }
    }
}
