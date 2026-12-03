namespace Domain.Exceptions;

public sealed class SessionExpiredException : Exception
{
    public SessionExpiredException()
        : base("The session has expired and can no longer be consumed.")
    {
    }
}
