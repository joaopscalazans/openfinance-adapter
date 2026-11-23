using Domain.Entities;
using Domain.Enums;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionCreationTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldInstantiateConnectionInPendingStatus()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = "user-123";
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        var connection = Connection.Create(id, userId, createdAt);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal(id, connection.Id);
        Assert.Equal(userId, connection.UserId);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Equal(createdAt, connection.CreatedAt);
        Assert.Equal(createdAt, connection.UpdatedAt);
    }

    [Fact]
    public void Create_ShouldInitializeWithAllExternalIdentifiersNull()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userId = "user-123";
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        // ProviderId, FinancialInstitutionId e ExternalConnectionId são nulos na criação (doc: connection-rules.md)
        var connection = Connection.Create(id, userId, createdAt);

        // Assert
        Assert.Null(connection.ProviderId);
        Assert.Null(connection.FinancialInstitutionId);
        Assert.Null(connection.ExternalConnectionId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenUserIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidUserId)
    {
        // Arrange
        var id = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            Connection.Create(id, invalidUserId!, createdAt)
        );

        Assert.Equal("userId", exception.ParamName);
        Assert.Contains("UserId cannot be empty.", exception.Message);
    }

    [Fact]
    public void Create_WithEmptyGuid_ShouldInstantiateWithoutException()
    {
        // Arrange
        var emptyId = Guid.Empty;
        var userId = "user-123";
        var createdAt = DateTime.UtcNow;

        // Act
        var connection = Connection.Create(emptyId, userId, createdAt);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal(Guid.Empty, connection.Id);
    }
}
