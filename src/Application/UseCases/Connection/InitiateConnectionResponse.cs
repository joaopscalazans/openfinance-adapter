namespace Application.UseCases.Connection;

public record InitiateConnectionResponse(
    Guid ConnectionId,
    string RedirectUrl);
