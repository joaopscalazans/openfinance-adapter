using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Exceptions;

public class InvalidConnectionSessionTransitionExceptionTests
{
    [Fact]
    public void Exception_ShouldInheritFromException()
    {
        // Arrange & Act
        var exception = new InvalidConnectionSessionTransitionException(
            ConnectionSessionStatus.Active,
            ConnectionSessionStatus.Consumed);

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
    }

    [Theory]
    [InlineData(ConnectionSessionStatus.Active, ConnectionSessionStatus.Consumed, "Invalid status transition from 'Active' to 'Consumed'.")]
    [InlineData(ConnectionSessionStatus.Active, ConnectionSessionStatus.Revoked, "Invalid status transition from 'Active' to 'Revoked'.")]
    [InlineData(ConnectionSessionStatus.Consumed, ConnectionSessionStatus.Consumed, "Invalid status transition from 'Consumed' to 'Consumed'.")]
    [InlineData(ConnectionSessionStatus.Consumed, ConnectionSessionStatus.Revoked, "Invalid status transition from 'Consumed' to 'Revoked'.")]
    [InlineData(ConnectionSessionStatus.Revoked, ConnectionSessionStatus.Consumed, "Invalid status transition from 'Revoked' to 'Consumed'.")]
    [InlineData(ConnectionSessionStatus.Revoked, ConnectionSessionStatus.Revoked, "Invalid status transition from 'Revoked' to 'Revoked'.")]
    public void Exception_Message_ShouldFormatCorrectly(
        ConnectionSessionStatus from,
        ConnectionSessionStatus to,
        string expectedMessage)
    {
        // Act
        var exception = new InvalidConnectionSessionTransitionException(from, to);

        // Assert
        Assert.Equal(expectedMessage, exception.Message);
    }
}
