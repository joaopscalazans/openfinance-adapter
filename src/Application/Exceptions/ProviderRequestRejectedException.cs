namespace Application.Exceptions;

public sealed class ProviderRequestRejectedException : Exception
{
    public ProviderRequestRejectedException(string message)
        : base(message)
    {
    }
}
