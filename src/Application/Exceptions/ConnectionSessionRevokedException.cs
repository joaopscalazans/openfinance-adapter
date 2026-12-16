namespace Application.Exceptions;

public sealed class ConnectionSessionRevokedException : Exception
{
    public ConnectionSessionRevokedException()
        : base("Connection session has been revoked.")
    {
    }
}
