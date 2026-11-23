using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionSessionTests;

public class ConnectionSessionConsumeTests
{
    private static ConnectionSession CreateActiveSession(DateTime? createdAt = null)
    {
        return ConnectionSession.Create(
            "session-active-id",
            "conn-123",
            "user-456",
            createdAt ?? new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
        );
    }

    [Fact]
    public void Consume_WhenActiveAndNotExpired_ShouldTransitionToConsumed()
    {
        // Arrange
        // Consume deve funcionar quando updatedAt < ExpiresAt (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var consumedAt = createdAt.AddMinutes(15); // Dentro dos 30 minutos de TTL

        // Act
        session.Consume(consumedAt);

        // Assert
        Assert.Equal(ConnectionSessionStatus.Consumed, session.Status);
        Assert.Equal(consumedAt, session.UpdatedAt);
    }

    [Fact]
    public void Consume_ShouldPreserveCreatedAtAndExpiresAt()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var expectedExpiresAt = createdAt.AddMinutes(30);

        // Act
        session.Consume(createdAt.AddMinutes(10));

        // Assert
        Assert.Equal(createdAt, session.CreatedAt);
        Assert.Equal(expectedExpiresAt, session.ExpiresAt);
    }

    [Fact]
    public void Consume_WhenSessionIsExpired_ShouldThrowSessionExpiredException()
    {
        // Arrange
        // Consume bloqueado quando updatedAt >= ExpiresAt (doc: connection-session-rules.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var expiredAt = createdAt.AddMinutes(30); // Exatamente no limite (>= ExpiresAt)

        // Act & Assert
        Assert.Throws<SessionExpiredException>(() =>
            session.Consume(expiredAt)
        );

        // Status não deve ter mudado
        Assert.Equal(ConnectionSessionStatus.Active, session.Status);
    }

    [Fact]
    public void Consume_WhenSessionIsExpiredPastDeadline_ShouldThrowSessionExpiredException()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var wayAfterExpiry = createdAt.AddHours(2); // Muito depois da expiração

        // Act & Assert
        Assert.Throws<SessionExpiredException>(() =>
            session.Consume(wayAfterExpiry)
        );
    }

    [Fact]
    public void Consume_WhenAlreadyConsumed_ShouldThrowInvalidConnectionSessionTransitionException()
    {
        // Arrange
        // CONSUMED é estado terminal — não pode ser consumido novamente (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        session.Consume(createdAt.AddMinutes(5));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionSessionTransitionException>(() =>
            session.Consume(createdAt.AddMinutes(10))
        );

        Assert.Contains("Invalid status transition from 'Consumed' to 'Consumed'.", exception.Message);
    }

    [Fact]
    public void Consume_WhenRevoked_ShouldThrowInvalidConnectionSessionTransitionException()
    {
        // Arrange
        // REVOKED é estado terminal — não pode ser consumido (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        session.Revoke(createdAt.AddMinutes(5));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionSessionTransitionException>(() =>
            session.Consume(createdAt.AddMinutes(10))
        );

        Assert.Contains("Invalid status transition from 'Revoked' to 'Consumed'.", exception.Message);
    }
}
