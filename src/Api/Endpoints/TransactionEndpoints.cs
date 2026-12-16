using Application.Exceptions;
using Application.UseCases.Transactions;

namespace Api.Endpoints;

public static class TransactionEndpoints
{
    public static RouteGroupBuilder MapTransactionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/accounts");

        group.MapGet("/{accountId}/transactions", ListAccountTransactionsAsync)
            .WithName("ListAccountTransactions");

        return group;
    }

    private static async Task<IResult> ListAccountTransactionsAsync(
        string accountId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? cursor,
        IListAccountTransactions listAccountTransactions,
        CancellationToken cancellationToken)
    {
        try
        {
            using var processingDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            processingDeadline.CancelAfter(TimeSpan.FromSeconds(8));
            var response = await listAccountTransactions.Execute(
                accountId,
                fromDate,
                toDate,
                cursor,
                processingDeadline.Token);
            return Results.Ok(response);
        }
        catch (ValidationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: exception.Message);
        }
        catch (ProviderResourceNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Account not found",
                detail: exception.Message);
        }
        catch (ProviderRequestRejectedException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid transaction query",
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
