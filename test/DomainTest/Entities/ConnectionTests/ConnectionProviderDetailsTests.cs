using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionProviderDetailsTests
{
    private static Connection CreatePendingConnection(DateTime? createdAt = null)
    {
        return Connection.Create(
            "user-123",
            createdAt ?? new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
        );
    }

    [Fact]
    public void SetProviderDetails_WhenPending_ShouldPopulateProviderAndInstitutionAndKeepPending()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        var updatedAt = new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc);

        // Act
        connection.SetProviderDetails("pluggy", "banco-inter", updatedAt);

        // Assert
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Equal("pluggy", connection.ProviderId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Null(connection.ExternalConnectionId);
        Assert.Equal(createdAt, connection.CreatedAt);
        Assert.Equal(updatedAt, connection.UpdatedAt);
    }

    [Fact]
    public void SetProviderDetails_WhenCalledMultipleTimesInPending_ShouldReplaceBothValuesAndUpdateTimestamp()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);
        connection.SetProviderDetails("pluggy", "banco-inter", new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc));

        var secondUpdate = new DateTime(2026, 1, 1, 10, 4, 0, DateTimeKind.Utc);

        // Act
        connection.SetProviderDetails("belvo", "itau", secondUpdate);

        // Assert
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Equal("belvo", connection.ProviderId);
        Assert.Equal("itau", connection.FinancialInstitutionId);
        Assert.Equal(secondUpdate, connection.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetProviderDetails_WhenProviderIdIsNullOrWhiteSpace_ShouldThrowArgumentExceptionWithoutMutating(string? invalidProviderId)
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.SetProviderDetails(invalidProviderId!, "banco-inter", createdAt.AddMinutes(1))
        );

        Assert.Equal("providerId", exception.ParamName);
        Assert.Null(connection.ProviderId);
        Assert.Null(connection.FinancialInstitutionId);
        Assert.Equal(createdAt, connection.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetProviderDetails_WhenFinancialInstitutionIdIsNullOrWhiteSpace_ShouldThrowArgumentExceptionWithoutMutating(string? invalidInstitutionId)
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = CreatePendingConnection(createdAt);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            connection.SetProviderDetails("pluggy", invalidInstitutionId!, createdAt.AddMinutes(1))
        );

        Assert.Equal("financialInstitutionId", exception.ParamName);
        Assert.Null(connection.ProviderId);
        Assert.Null(connection.FinancialInstitutionId);
        Assert.Equal(createdAt, connection.UpdatedAt);
    }

    [Fact]
    public void SetProviderDetails_WhenActive_ShouldThrowInvalidConnectionOperationException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.SetProviderDetails("pluggy", "banco-inter", new DateTime(2026, 1, 1, 10, 1, 0, DateTimeKind.Utc));
        connection.Activate("ext-conn-1", new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionOperationException>(() =>
            connection.SetProviderDetails("belvo", "itau", new DateTime(2026, 1, 1, 10, 3, 0, DateTimeKind.Utc))
        );

        Assert.Contains("Active", exception.Message);
        Assert.Equal("pluggy", connection.ProviderId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
    }

    [Fact]
    public void SetProviderDetails_WhenRequiresReauthorization_ShouldThrowInvalidConnectionOperationException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.SetProviderDetails("pluggy", "banco-inter", new DateTime(2026, 1, 1, 10, 1, 0, DateTimeKind.Utc));
        connection.Activate("ext-conn-1", new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc));
        connection.RequireReauthorization(new DateTime(2026, 1, 1, 10, 3, 0, DateTimeKind.Utc));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionOperationException>(() =>
            connection.SetProviderDetails("belvo", "itau", new DateTime(2026, 1, 1, 10, 4, 0, DateTimeKind.Utc))
        );

        Assert.Contains("RequiresReauthorization", exception.Message);
    }

    [Fact]
    public void SetProviderDetails_WhenDisconnected_ShouldThrowInvalidConnectionOperationException()
    {
        // Arrange
        var connection = CreatePendingConnection();
        connection.Disconnect(new DateTime(2026, 1, 1, 10, 1, 0, DateTimeKind.Utc));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionOperationException>(() =>
            connection.SetProviderDetails("pluggy", "banco-inter", new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc))
        );

        Assert.Contains("Disconnected", exception.Message);
    }
}
