using Domain.Entities;
using Domain.Enums;

namespace DomainTest.Entities.ConnectionSessionTests;

public class ConnectionSessionCreationTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldInstantiateSessionInActiveStatus()
    {
        // Arrange
        var sessionId = "session-opaque-id-123";
        var connectionId = "conn-456";
        var userId = "user-789";
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        var session = ConnectionSession.Create(sessionId, connectionId, userId, createdAt);

        // Assert
        Assert.NotNull(session);
        Assert.Equal(sessionId, session.Id);
        Assert.Equal(connectionId, session.ConnectionId);
        Assert.Equal(userId, session.UserId);
        Assert.Equal(ConnectionSessionStatus.Active, session.Status);
        Assert.Equal(createdAt, session.CreatedAt);
        Assert.Equal(createdAt, session.UpdatedAt);
    }

    [Fact]
    public void Create_ShouldSetExpiresAtToThirtyMinutesAfterCreatedAt()
    {
        // Arrange
        // TTL de 30 minutos fixo na criação (doc: connection-session.md, connection-session-rules.md)
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var expectedExpiresAt = createdAt.AddMinutes(30);

        // Act
        var session = ConnectionSession.Create("session-id", "conn-id", "user-id", createdAt);

        // Assert
        Assert.Equal(expectedExpiresAt, session.ExpiresAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenConnectionIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidConnectionId)
    {
        // Arrange
        // ConnectionId é parâmetro obrigatório e não vazio (doc: connection-session-rules.md)
        var createdAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            ConnectionSession.Create("session-id", invalidConnectionId!, "user-id", createdAt)
        );

        Assert.Equal("connectionId", exception.ParamName);
        Assert.Contains("ConnectionId cannot be empty.", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenUserIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidUserId)
    {
        // Arrange
        // UserId é parâmetro obrigatório e não vazio (doc: connection-session-rules.md)
        var createdAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            ConnectionSession.Create("session-id", "conn-id", invalidUserId!, createdAt)
        );

        Assert.Equal("userId", exception.ParamName);
        Assert.Contains("UserId cannot be empty.", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenIdIsNullOrWhiteSpace_ShouldThrowArgumentException(string? invalidId)
    {
        // Arrange
        // Id deve ser opaco e não vazio (doc: connection-session-rules.md)
        var createdAt = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            ConnectionSession.Create(invalidId!, "conn-id", "user-id", createdAt)
        );

        Assert.Equal("id", exception.ParamName);
        Assert.Contains("Id cannot be empty.", exception.Message);
    }

    [Fact]
    public void Create_ConnectionIdAndUserIdShouldBeImmutableAfterCreation()
    {
        // Arrange
        // ConnectionId e UserId são imutáveis (doc: connection-session.md, connection-session-rules.md)
        var connectionId = "conn-immutable";
        var userId = "user-immutable";

        // Act
        var session = ConnectionSession.Create("session-id", connectionId, userId, DateTime.UtcNow);

        // Assert — verificação via propriedades somente leitura
        Assert.Equal(connectionId, session.ConnectionId);
        Assert.Equal(userId, session.UserId);
    }
}
