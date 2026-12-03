namespace Application.Exceptions;

public sealed class ConnectionSessionNotFoundException : Exception
{
    public ConnectionSessionNotFoundException()
        : base("Connection session was not found or has expired.")
    {
    }
}
