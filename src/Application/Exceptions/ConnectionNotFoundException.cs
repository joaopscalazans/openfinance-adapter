namespace Application.Exceptions;

public sealed class ConnectionNotFoundException : Exception
{
    public ConnectionNotFoundException()
        : base("Connection not found.")
    {
    }
}
