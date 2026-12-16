using Domain.Enums;

namespace Domain.Exceptions;

public sealed class InvalidConnectionSessionTransitionException : Exception
{
    public InvalidConnectionSessionTransitionException(ConnectionSessionStatus from, ConnectionSessionStatus to)
        : base($"Invalid status transition from '{from}' to '{to}'.")
    {
    }
}
