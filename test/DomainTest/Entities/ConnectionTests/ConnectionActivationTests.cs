using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionActivationTests
{
    private static Connection CreatePendingConnection(DateTime? createdAt = null)
    {
        return Connection.Create(
            "user-123",
            createdAt ?? new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
        );
    }

    [Fact]
    public void Activate_FromPendingWithProviderDetailsSet_ShouldTransitionToActive()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        var providerId = "pluggy";
        var institutionId = "banco-inter";
        connection.SetProviderDetails(providerId, institutionId, new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc));

        var updatedAt = new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc);
        var externalId = "ext-conn-999";

        // Act
        connection.Activate(externalId, updatedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal(providerId, connection.ProviderId);
        Assert.Equal(externalId, connection.ExternalConnectionId);
        Assert.Equal(institutionId, connection.FinancialInstitutionId);
        Assert.Equal(updatedAt, connection.UpdatedAt);
        Assert.Equal(createdAt, connection.CreatedAt);
    }

    [Fact]
    public void Activate_FromPendingWithoutProviderDetails_ShouldThrowInvalidConnectionOperationException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        var updatedAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionOperationException>(() =>
            connection.Activate("ext-123", updatedAt)
        );

        Assert.Contains("ProviderId and FinancialInstitutionId must be set", exception.Message);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Null(connection.ExternalConnectionId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Activate_WhenExternalConnectionIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidExternalId)
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.SetProviderDetails("pluggy", "banco-inter", DateTime.UtcNow);
        var updatedAt = DateTime.UtcNow.AddMinutes(1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.Activate(invalidExternalId!, updatedAt)
        );

        Assert.Equal("externalConnectionId", exception.ParamName);
        Assert.Contains("ExternalConnectionId is required to activate a connection.", exception.Message);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
    }

    [Fact]
    public void Activate_FromRequiresReauthorization_ShouldTransitionToActive()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        connection.SetProviderDetails("pluggy", "banco-inter", new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc));
        connection.Activate("ext-conn-1", new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc));
        connection.RequireReauthorization(new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc));

        var reauthorizedAt = new DateTime(2026, 1, 1, 11, 30, 0, DateTimeKind.Utc);
        var newExternalId = "ext-conn-reauthorized";

        // Act
        connection.Activate(newExternalId, reauthorizedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal(newExternalId, connection.ExternalConnectionId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Equal("pluggy", connection.ProviderId);
        Assert.Equal(reauthorizedAt, connection.UpdatedAt);
        Assert.Equal(createdAt, connection.CreatedAt);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.SetProviderDetails("pluggy", "banco-inter", DateTime.UtcNow);
        connection.Activate("ext-conn-1", DateTime.UtcNow.AddMinutes(1));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.Activate("ext-conn-2", DateTime.UtcNow.AddMinutes(5))
        );

        Assert.Contains("Invalid status transition from 'Active' to 'Active'.", exception.Message);
    }

    [Fact]
    public void Activate_FromDisconnected_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.Disconnect(DateTime.UtcNow);

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.Activate("ext-conn-1", DateTime.UtcNow.AddMinutes(1))
        );

        Assert.Contains("Invalid status transition from 'Disconnected' to 'Active'.", exception.Message);
    }
}
