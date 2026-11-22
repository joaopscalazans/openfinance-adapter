using Domain.Entities;
using Domain.Enums;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionCreationTests
{
    [Fact]
    public void Create_WithoutFinancialInstitutionId_ShouldInstantiateConnectionWithNullInstitutionInPendingStatus()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = "user-123";
        var providerId = "pluggy";
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        var connection = Connection.Create(id, userId, providerId, createdAt);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal(id, connection.Id);
        Assert.Equal(userId, connection.UserId);
        Assert.Null(connection.FinancialInstitutionId);
        Assert.Equal(providerId, connection.ProviderId);
        Assert.Null(connection.ExternalConnectionId);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Equal(createdAt, connection.CreatedAt);
        Assert.Equal(createdAt, connection.UpdatedAt);
    }

    [Fact]
    public void Create_WithInitialFinancialInstitutionId_ShouldInstantiateWithInstitution()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = "user-123";
        var providerId = "pluggy";
        var institutionId = "banco-inter";
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        var connection = Connection.Create(id, userId, providerId, createdAt, institutionId);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal(institutionId, connection.FinancialInstitutionId);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenUserIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidUserId)
    {
        // Arrange
        var id = Guid.NewGuid();
        var providerId = "pluggy";
        var createdAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            Connection.Create(id, invalidUserId!, providerId, createdAt)
        );

        Assert.Equal("userId", exception.ParamName);
        Assert.Contains("UserId cannot be empty.", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenProviderIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidProviderId)
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = "user-123";
        var createdAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            Connection.Create(id, userId, invalidProviderId!, createdAt)
        );

        Assert.Equal("providerId", exception.ParamName);
        Assert.Contains("ProviderId cannot be empty.", exception.Message);
    }

    [Fact]
    public void Create_WithEmptyGuid_ShouldInstantiateWithoutException()
    {
        // Arrange
        var emptyId = Guid.Empty;
        var userId = "user-123";
        var providerId = "pluggy";
        var createdAt = DateTime.UtcNow;

        // Act
        var connection = Connection.Create(emptyId, userId, providerId, createdAt);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal(Guid.Empty, connection.Id);
    }
}
