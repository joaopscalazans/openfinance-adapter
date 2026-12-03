using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionSessionTests;

public class ConnectionSessionRevokeTests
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
    public void Revoke_WhenActive_ShouldTransitionToRevoked()
    {
        // Arrange
        // ACTIVE -> REVOKED é transição permitida (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var revokedAt = createdAt.AddMinutes(5);

        // Act
        session.Revoke(revokedAt);

        // Assert
        Assert.Equal(ConnectionSessionStatus.Revoked, session.Status);
        Assert.Equal(revokedAt, session.UpdatedAt);
    }

    [Fact]
    public void Revoke_WhenActiveButExpired_ShouldStillTransitionToRevoked()
    {
        // Arrange
        // Sessão expirada mas ACTIVE pode ser revogada para fins de auditoria (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var revokedAt = createdAt.AddHours(2); // Depois da expiração

        // Act
        session.Revoke(revokedAt);

        // Assert
        Assert.Equal(ConnectionSessionStatus.Revoked, session.Status);
        Assert.Equal(revokedAt, session.UpdatedAt);
    }

    [Fact]
    public void Revoke_ShouldPreserveCreatedAtAndExpiresAt()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var expectedExpiresAt = createdAt.AddMinutes(30);

        // Act
        session.Revoke(createdAt.AddMinutes(5));

        // Assert
        Assert.Equal(createdAt, session.CreatedAt);
        Assert.Equal(expectedExpiresAt, session.ExpiresAt);
    }

    [Fact]
    public void Revoke_WhenAlreadyConsumed_ShouldThrowInvalidConnectionSessionTransitionException()
    {
        // Arrange
        // Sessão CONSUMED não pode ser revogada — estado terminal (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        session.Consume(createdAt.AddMinutes(10));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionSessionTransitionException>(() =>
            session.Revoke(createdAt.AddMinutes(15))
        );

        Assert.Contains("Invalid status transition from 'Consumed' to 'Revoked'.", exception.Message);
    }

    [Fact]
    public void Revoke_WhenAlreadyRevoked_ShouldThrowInvalidConnectionSessionTransitionException()
    {
        // Arrange
        // REVOKED é estado terminal (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        session.Revoke(createdAt.AddMinutes(5));

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionSessionTransitionException>(() =>
            session.Revoke(createdAt.AddMinutes(10))
        );

        Assert.Contains("Invalid status transition from 'Revoked' to 'Revoked'.", exception.Message);
    }
}
