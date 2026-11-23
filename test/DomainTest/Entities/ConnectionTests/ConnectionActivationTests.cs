using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionActivationTests
{
    private static Connection CreatePendingConnection(DateTime? createdAt = null)
    {
        // Connection.Create não recebe providerId — ele nasce nulo (doc: connection-rules.md)
        return Connection.Create(
            Guid.NewGuid(),
            "user-123",
            createdAt ?? new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
        );
    }

    [Fact]
    public void Activate_FromPendingWithAllRequiredParameters_ShouldTransitionToActive()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        var updatedAt = new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc);
        var providerId = "pluggy";
        var externalId = "ext-conn-999";
        var institutionId = "banco-inter";

        // Act
        // Activate exige os 4 parâmetros: providerId, externalConnectionId, financialInstitutionId, updatedAt (doc: connection-lifecycle.md)
        connection.Activate(providerId, externalId, institutionId, updatedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal(providerId, connection.ProviderId);
        Assert.Equal(externalId, connection.ExternalConnectionId);
        Assert.Equal(institutionId, connection.FinancialInstitutionId);
        Assert.Equal(updatedAt, connection.UpdatedAt);
        Assert.Equal(createdAt, connection.CreatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Activate_WhenProviderIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidProviderId)
    {
        // Arrange
        var connection = CreatePendingConnection();
        var updatedAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.Activate(invalidProviderId!, "ext-123", "banco-inter", updatedAt)
        );

        Assert.Equal("providerId", exception.ParamName);
        Assert.Contains("ProviderId is required to activate a connection.", exception.Message);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Activate_WhenExternalConnectionIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidExternalId)
    {
        // Arrange
        var connection = CreatePendingConnection();
        var updatedAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.Activate("pluggy", invalidExternalId!, "banco-inter", updatedAt)
        );

        Assert.Equal("externalConnectionId", exception.ParamName);
        Assert.Contains("ExternalConnectionId is required to activate a connection.", exception.Message);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Activate_WhenFinancialInstitutionIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidInstitutionId)
    {
        // Arrange
        var connection = CreatePendingConnection();
        var updatedAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.Activate("pluggy", "ext-123", invalidInstitutionId!, updatedAt)
        );

        Assert.Equal("financialInstitutionId", exception.ParamName);
        Assert.Contains("FinancialInstitutionId is required to activate a connection.", exception.Message);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Null(connection.ExternalConnectionId);
        Assert.Null(connection.FinancialInstitutionId);
    }

    [Fact]
    public void Activate_FromRequiresReauthorization_ShouldTransitionToActive()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        connection.Activate("pluggy", "ext-conn-1", "banco-inter", new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc));
        connection.RequireReauthorization(new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc));

        var reauthorizedAt = new DateTime(2026, 1, 1, 11, 30, 0, DateTimeKind.Utc);
        var newExternalId = "ext-conn-reauthorized";

        // Act
        connection.Activate("pluggy", newExternalId, "banco-inter", reauthorizedAt);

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
        connection.Activate("pluggy", "ext-conn-1", "banco-inter", DateTime.UtcNow);

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.Activate("pluggy", "ext-conn-2", "banco-inter", DateTime.UtcNow.AddMinutes(5))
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
            connection.Activate("pluggy", "ext-conn-1", "banco-inter", DateTime.UtcNow.AddMinutes(1))
        );

        Assert.Contains("Invalid status transition from 'Disconnected' to 'Active'.", exception.Message);
    }
}
