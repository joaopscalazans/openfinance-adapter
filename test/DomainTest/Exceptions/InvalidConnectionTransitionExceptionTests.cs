using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Exceptions;

public class InvalidConnectionTransitionExceptionTests
{
    [Fact]
    public void Exception_ShouldInheritFromException()
    {
        // Arrange & Act
        var exception = new InvalidConnectionTransitionException(ConnectionStatus.Pending, ConnectionStatus.RequiresReauthorization);

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
    }

    [Theory]
    [InlineData(ConnectionStatus.Pending, ConnectionStatus.RequiresReauthorization, "Invalid status transition from 'Pending' to 'RequiresReauthorization'.")]
    [InlineData(ConnectionStatus.Active, ConnectionStatus.Active, "Invalid status transition from 'Active' to 'Active'.")]
    [InlineData(ConnectionStatus.Disconnected, ConnectionStatus.Active, "Invalid status transition from 'Disconnected' to 'Active'.")]
    [InlineData(ConnectionStatus.Disconnected, ConnectionStatus.Disconnected, "Invalid status transition from 'Disconnected' to 'Disconnected'.")]
    public void Exception_Message_ShouldFormatCorrectly(
        ConnectionStatus from,
        ConnectionStatus to,
        string expectedMessage)
    {
        // Act
        var exception = new InvalidConnectionTransitionException(from, to);

        // Assert
        Assert.Equal(expectedMessage, exception.Message);
    }
}
