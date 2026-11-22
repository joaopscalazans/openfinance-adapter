using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionActivationTests
{
    private static Connection CreatePendingConnection(DateTime? createdAt = null, string? institutionId = null)
    {
        return Connection.Create(
            Guid.NewGuid(),
            "user-123",
            "provider-abc",
            createdAt ?? new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc),
            institutionId
        );
    }

    [Fact]
    public void Activate_FromPendingWithValidExternalIdAndInstitutionId_ShouldTransitionToActive()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        var updatedAt = new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc);
        var externalId = "ext-conn-999";
        var institutionId = "banco-inter";

        // Act
        connection.Activate(externalId, institutionId, updatedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal(externalId, connection.ExternalConnectionId);
        Assert.Equal(institutionId, connection.FinancialInstitutionId);
        Assert.Equal(updatedAt, connection.UpdatedAt);
        Assert.Equal(createdAt, connection.CreatedAt);
    }

    [Fact]
    public void Activate_WhenInstitutionIdAlreadyDefinedInCreation_CanActivateWithExternalIdOnly()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt, "itau");
        var updatedAt = new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc);
        var externalId = "ext-conn-999";

        // Act
        connection.Activate(externalId, updatedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal(externalId, connection.ExternalConnectionId);
        Assert.Equal("itau", connection.FinancialInstitutionId);
        Assert.Equal(updatedAt, connection.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Activate_WhenFinancialInstitutionIdNotProvidedAndNotSet_ShouldThrowArgumentException(string? invalidInstitutionId)
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt); // FinancialInstitutionId is null
        var updatedAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.Activate("ext-123", invalidInstitutionId, updatedAt)
        );

        Assert.Equal("financialInstitutionId", exception.ParamName);
        Assert.Contains("FinancialInstitutionId is required to activate a connection.", exception.Message);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Null(connection.ExternalConnectionId);
        Assert.Null(connection.FinancialInstitutionId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Activate_WhenExternalConnectionIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidExternalId)
    {
        // Arrange
        var connection = CreatePendingConnection(institutionId: "banco-inter");
        var updatedAt = DateTime.UtcNow;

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
        connection.Activate("ext-conn-1", "banco-inter", new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc));
        connection.RequireReauthorization(new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc));

        var reauthorizedAt = new DateTime(2026, 1, 1, 11, 30, 0, DateTimeKind.Utc);
        var newExternalId = "ext-conn-reauthorized";

        // Act
        connection.Activate(newExternalId, reauthorizedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal(newExternalId, connection.ExternalConnectionId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Equal(reauthorizedAt, connection.UpdatedAt);
        Assert.Equal(createdAt, connection.CreatedAt);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_ShouldThrowInvalidConnectionTransitionException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.Activate("ext-conn-1", "banco-inter", DateTime.UtcNow);

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
            connection.Activate("ext-conn-2", "banco-inter", DateTime.UtcNow.AddMinutes(5))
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
            connection.Activate("ext-conn-1", "banco-inter", DateTime.UtcNow.AddMinutes(1))
        );

        Assert.Contains("Invalid status transition from 'Disconnected' to 'Active'.", exception.Message);
    }
}
