namespace Application.Exceptions;

public sealed class ProviderResourceNotFoundException : Exception
{
    public ProviderResourceNotFoundException(string message)
        : base(message)
    {
    }
}
