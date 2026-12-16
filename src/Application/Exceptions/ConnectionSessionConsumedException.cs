namespace Application.Exceptions;

public sealed class ConnectionSessionConsumedException : Exception
{
    public ConnectionSessionConsumedException()
        : base("Connection session has already been consumed.")
    {
    }
}
