using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionReauthorizationTests
{
    private static Connection CreateActiveConnection(string externalId = "ext-conn-123", string institutionId = "banco-inter")
    {
        // Connection.Create não recebe providerId (doc: connection-rules.md)
        var connection = Connection.Create(
            Guid.NewGuid(),
            "user-123",
            new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
        );
        // Activate exige providerId, externalConnectionId, financialInstitutionId (doc: connection-lifecycle.md)
        connection.Activate("provider-abc", externalId, institutionId, new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc));
        return connection;
    }

    [Fact]
    public void RequireReauthorization_FromActive_ShouldTransitionToRequiresReauthorization()
    {
        // Arrange
        var connection = CreateActiveConnection();
        var reauthTime = new DateTime(2026, 1, 2, 8, 0, 0, DateTimeKind.Utc);

        // Act
        connection.RequireReauthorization(reauthTime);

        // Assert
        Assert.Equal(ConnectionStatus.RequiresReauthorization, connection.Status);
        Assert.Equal(reauthTime, connection.UpdatedAt);
    }

    [Fact]
    public void RequireReauthorization_ShouldPreserveExternalConnectionIdAndFinancialInstitutionId()
    {
        // Arrange
        const string originalExternalId = "ext-conn-persistent";
        const string originalInstitutionId = "banco-inter-persistent";
        var connection = CreateActiveConnection(originalExternalId, originalInstitutionId);

        // Act
        connection.RequireReauthorization(DateTime.UtcNow);

        // Assert
        Assert.Equal(originalExternalId, connection.ExternalConnectionId);
        Assert.Equal(originalInstitutionId, connection.FinancialInstitutionId);
    }

    [Fact]
    public void RequireReauthorization_FromPending_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = Connection.Create(
            Guid.NewGuid(),
            "user-123",
            DateTime.UtcNow
        );

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.RequireReauthorization(DateTime.UtcNow.AddMinutes(1))
        );

        Assert.Contains("Invalid status transition from 'Pending' to 'RequiresReauthorization'.", exception.Message);
    }

    [Fact]
    public void RequireReauthorization_WhenAlreadyInRequiresReauthorization_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = CreateActiveConnection();
        connection.RequireReauthorization(DateTime.UtcNow);

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.RequireReauthorization(DateTime.UtcNow.AddMinutes(5))
        );

        Assert.Contains("Invalid status transition from 'RequiresReauthorization' to 'RequiresReauthorization'.", exception.Message);
    }

    [Fact]
    public void RequireReauthorization_FromDisconnected_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = CreateActiveConnection();
        connection.Disconnect(DateTime.UtcNow);

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.RequireReauthorization(DateTime.UtcNow.AddMinutes(5))
        );

        Assert.Contains("Invalid status transition from 'Disconnected' to 'RequiresReauthorization'.", exception.Message);
    }
}
