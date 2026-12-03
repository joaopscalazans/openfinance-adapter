using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Services.Api;

namespace Web.Pages.Connections;

public sealed class ConnectModel(
    ApiClient apiClient,
    ILogger<ConnectModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string SessionId { get; set; } = string.Empty;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAccessAsync(
        [FromBody] AccessConnectionSessionRequest? request,
        CancellationToken cancellationToken)
    {
        try
        {
            return new JsonResult(await apiClient.AccessAsync(SessionId, request?.OauthRedirectUri, cancellationToken));
        }
        catch (ApiClientException exception)
        {
            return ApiFailure(exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "The API could not be reached while accessing a connection session.");
            return ServiceUnavailable();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The API timed out while accessing a connection session.");
            return ServiceUnavailable();
        }
    }

    public async Task<IActionResult> OnPostCompleteAsync(
        [FromBody] CompleteConnectionSessionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await apiClient.CompleteAsync(SessionId, request, cancellationToken);
            return new JsonResult(response);
        }
        catch (ApiClientException exception)
        {
            return ApiFailure(exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "The API could not be reached while completing a connection session.");
            return ServiceUnavailable();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The API timed out while completing a connection session.");
            return ServiceUnavailable();
        }
    }

    public async Task<IActionResult> OnPostCloseAsync(CancellationToken cancellationToken)
    {
        try
        {
            await apiClient.CloseAsync(SessionId, cancellationToken);
            return new NoContentResult();
        }
        catch (ApiClientException exception)
        {
            return ApiFailure(exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "The API could not be reached while closing a connection session.");
            return ServiceUnavailable();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The API timed out while closing a connection session.");
            return ServiceUnavailable();
        }
    }

    private IActionResult ApiFailure(ApiClientException exception)
    {
        var (statusCode, message) = exception.StatusCode switch
        {
            HttpStatusCode.BadRequest => (StatusCodes.Status400BadRequest, "Não foi possível validar os dados enviados."),
            HttpStatusCode.NotFound => (StatusCodes.Status404NotFound, "Este link de conexão é inválido ou expirou."),
            HttpStatusCode.Conflict => (StatusCodes.Status409Conflict, "Este link de conexão já foi utilizado ou não pode mais ser usado."),
            HttpStatusCode.Gone => (StatusCodes.Status410Gone, "Este link de conexão foi cancelado."),
            HttpStatusCode.ServiceUnavailable => (StatusCodes.Status503ServiceUnavailable, "O serviço está temporariamente indisponível. Tente novamente mais tarde."),
            _ => (StatusCodes.Status502BadGateway, "Não foi possível concluir a solicitação. Tente novamente mais tarde.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogWarning(exception, "The API returned an unsuccessful response for a connection session request.");
        }

        return StatusCode(statusCode, new ApiErrorResponse(message));
    }

    private ObjectResult ServiceUnavailable() =>
        StatusCode(
            StatusCodes.Status503ServiceUnavailable,
            new ApiErrorResponse("O serviço está temporariamente indisponível. Tente novamente mais tarde."));

    public sealed record ApiErrorResponse(string Message);
}
