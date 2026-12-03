namespace Application.UseCases.Connection;

public interface IProcessPluggyItemLoginSucceeded
{
    Task Execute(PluggyItemLoginSucceededEvent webhookEvent, CancellationToken cancellationToken = default);
}

public sealed record PluggyItemLoginSucceededEvent(
    string EventId,
    string ItemId,
    string ClientUserId);
