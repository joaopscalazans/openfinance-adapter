namespace Application.UseCases.Connection;

public interface ICompleteConnection
{
    Task<CompleteConnectionResponse> Execute(
        string sessionId,
        CompleteConnectionRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record CompleteConnectionRequest(
    string Provider,
    string InstitutionId,
    string InstitutionName,
    string ExternalId);

public sealed record CompleteConnectionResponse(bool AlreadyRegistered);
