namespace Application.UseCases.Connection;

public interface ICloseConnection
{
    Task Execute(string sessionId, CancellationToken cancellationToken = default);
}
