namespace Application.UseCases.Connection;

public interface IInitiateConnection
{
    Task<InitiateConnectionResponse> Execute(
        InitiateConnectionRequest request, 
        CancellationToken cancellationToken = default);
}
