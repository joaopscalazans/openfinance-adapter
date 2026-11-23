using Domain.Entities;
using Domain.Enums;

namespace DomainTest.Entities.ConnectionSessionTests;

public class ConnectionSessionIsValidTests
{
    private static ConnectionSession CreateActiveSession(DateTime createdAt)
    {
        return ConnectionSession.Create("session-id", "conn-id", "user-id", createdAt);
    }

    [Fact]
    public void IsValid_WhenActiveAndBeforeExpiry_ShouldReturnTrue()
    {
        // Arrange
        // IsValid retorna true somente se ACTIVE e now < ExpiresAt (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var checkTime = createdAt.AddMinutes(15); // Dentro dos 30 minutos de TTL

        // Act
        var isValid = session.IsValid(checkTime);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_WhenActiveButExactlyAtExpiry_ShouldReturnFalse()
    {
        // Arrange
        // now < ExpiresAt — exatamente no limite não é válido (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var checkTime = createdAt.AddMinutes(30); // Exatamente em ExpiresAt

        // Act
        var isValid = session.IsValid(checkTime);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValid_WhenActiveButAfterExpiry_ShouldReturnFalse()
    {
        // Arrange
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        var checkTime = createdAt.AddHours(1); // Após a expiração

        // Act
        var isValid = session.IsValid(checkTime);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValid_WhenConsumed_ShouldReturnFalse()
    {
        // Arrange
        // CONSUMED é terminal — IsValid retorna false independente do tempo (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        session.Consume(createdAt.AddMinutes(5));

        var checkTime = createdAt.AddMinutes(6); // Ainda dentro do TTL original

        // Act
        var isValid = session.IsValid(checkTime);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValid_WhenRevoked_ShouldReturnFalse()
    {
        // Arrange
        // REVOKED é terminal — IsValid retorna false independente do tempo (doc: connection-session-lifecycle.md)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var session = CreateActiveSession(createdAt);
        session.Revoke(createdAt.AddMinutes(5));

        var checkTime = createdAt.AddMinutes(6); // Ainda dentro do TTL original

        // Act
        var isValid = session.IsValid(checkTime);

        // Assert
        Assert.False(isValid);
    }
}
