using Domain.Enums;

namespace Domain.Exceptions;

public sealed class InvalidConnectionTransitionException : Exception
{
    public InvalidConnectionTransitionException(ConnectionStatus from, ConnectionStatus to)
        : base($"Invalid status transition from '{from}' to '{to}'.")
    {
    }
}
