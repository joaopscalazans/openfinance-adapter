namespace Application.Exceptions;

public sealed class ConnectionConflictException : Exception
{
    public ConnectionConflictException(string message)
        : base(message)
    {
    }
}
