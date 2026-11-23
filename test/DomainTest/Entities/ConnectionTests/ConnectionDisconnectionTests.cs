using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionDisconnectionTests
{
    private static Connection CreatePendingConnection()
    {
        // Connection.Create não recebe providerId (doc: connection-rules.md)
        return Connection.Create(
            Guid.NewGuid(),
            "user-123",
            new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
        );
    }

    private static Connection CreateActiveConnection()
    {
        var connection = CreatePendingConnection();
        // Activate exige providerId, externalConnectionId, financialInstitutionId (doc: connection-lifecycle.md)
        connection.Activate("provider-abc", "ext-conn-123", "itau", new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc));
        return connection;
    }

    private static Connection CreateRequiresReauthorizationConnection()
    {
        var connection = CreateActiveConnection();
        connection.RequireReauthorization(new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc));
        return connection;
    }

    [Fact]
    public void Disconnect_FromPending_ShouldTransitionToDisconnected()
    {
        // Arrange
        var connection = CreatePendingConnection();
        var disconnectTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        connection.Disconnect(disconnectTime);

        // Assert
        Assert.Equal(ConnectionStatus.Disconnected, connection.Status);
        Assert.Equal(disconnectTime, connection.UpdatedAt);
    }

    [Fact]
    public void Disconnect_FromActive_ShouldTransitionToDisconnected()
    {
        // Arrange
        var connection = CreateActiveConnection();
        var disconnectTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        connection.Disconnect(disconnectTime);

        // Assert
        Assert.Equal(ConnectionStatus.Disconnected, connection.Status);
        Assert.Equal(disconnectTime, connection.UpdatedAt);
    }

    [Fact]
    public void Disconnect_FromRequiresReauthorization_ShouldTransitionToDisconnected()
    {
        // Arrange
        var connection = CreateRequiresReauthorizationConnection();
        var disconnectTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        connection.Disconnect(disconnectTime);

        // Assert
        Assert.Equal(ConnectionStatus.Disconnected, connection.Status);
        Assert.Equal(disconnectTime, connection.UpdatedAt);
    }

    [Fact]
    public void Disconnect_WhenAlreadyDisconnected_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = CreateActiveConnection();
        connection.Disconnect(DateTime.UtcNow);

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.Disconnect(DateTime.UtcNow.AddMinutes(5))
        );

        Assert.Contains("Invalid status transition from 'Disconnected' to 'Disconnected'.", exception.Message);
    }

    [Fact]
    public void Disconnect_ShouldPreserveIdentifiersAndCreatedAt()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = "user-preserve";
        var createdAt = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        const string providerId = "pluggy";
        const string externalId = "ext-conn-preserve";
        const string institutionId = "banco-inter-preserve";

        var connection = Connection.Create(id, userId, createdAt);
        connection.Activate(providerId, externalId, institutionId, new DateTime(2026, 1, 1, 9, 30, 0, DateTimeKind.Utc));

        var disconnectedAt = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc);

        // Act
        connection.Disconnect(disconnectedAt);

        // Assert
        Assert.Equal(id, connection.Id);
        Assert.Equal(userId, connection.UserId);
        Assert.Equal(providerId, connection.ProviderId);
        Assert.Equal(institutionId, connection.FinancialInstitutionId);
        Assert.Equal(externalId, connection.ExternalConnectionId);
        Assert.Equal(createdAt, connection.CreatedAt);
        Assert.Equal(disconnectedAt, connection.UpdatedAt);
        Assert.Equal(ConnectionStatus.Disconnected, connection.Status);
    }
}
