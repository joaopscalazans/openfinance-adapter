namespace Domain.Exceptions;

public sealed class InvalidConnectionOperationException : Exception
{
    public InvalidConnectionOperationException(string message)
        : base(message)
    {
    }
}
