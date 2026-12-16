namespace Application.Abstractions.Common;

public interface IRedirectUrlBuilder
{
    string Build(string sessionId);
}
