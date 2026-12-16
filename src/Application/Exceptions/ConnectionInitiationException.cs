namespace Application.Exceptions;

public class ConnectionInitiationException : Exception
{
    public ConnectionInitiationException(string message, Exception innerException) 
        : base(message, innerException) { }
}
