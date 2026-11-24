using Domain.Entities;
using Domain.Enums;
using Infrastructure.Session;
using InfrastructureTest.Helpers;

namespace InfrastructureTest.Session;

public class ConnectionSessionRepositoryTests
{
    [Theory]
    [InlineData("ACTIVE")]
    [InlineData("CONSUMED")]
    [InlineData("REVOKED")]
    public async Task SaveAndGetAsync_ShouldRoundTripSessionState(string expectedStatus)
    {
        var cache = new FakeDistributedCache();
        var repository = new ConnectionSessionRepository(cache);
        var createdAt = DateTime.UtcNow;
        var session = ConnectionSession.Create("session-1", "connection-1", "user-1", createdAt);

        switch (expectedStatus)
        {
            case "CONSUMED":
                session.Consume(createdAt.AddMinutes(1));
                break;
            case "REVOKED":
                session.Revoke(createdAt.AddMinutes(1));
                break;
        }

        await repository.SaveAsync(session);
        var result = await repository.GetByIdAsync(session.Id);

        Assert.NotNull(result);
        Assert.Equal(session.Id, result.Id);
        Assert.Equal(session.ConnectionId, result.ConnectionId);
        Assert.Equal(session.UserId, result.UserId);
        Assert.Equal(expectedStatus, result.Status.ToString().ToUpperInvariant());
        Assert.Equal(session.CreatedAt, result.CreatedAt);
        Assert.Equal(session.ExpiresAt, result.ExpiresAt);
        Assert.Equal(session.UpdatedAt, result.UpdatedAt);
    }

    [Fact]
    public async Task SaveAsync_ShouldSetAbsoluteExpirationFromSessionExpiry()
    {
        var cache = new FakeDistributedCache();
        var repository = new ConnectionSessionRepository(cache);
        var createdAt = DateTime.UtcNow;
        var session = ConnectionSession.Create("session-1", "connection-1", "user-1", createdAt);

        await repository.SaveAsync(session);

        Assert.Equal(
            new DateTimeOffset(session.ExpiresAt),
            cache.LastSetOptions?.AbsoluteExpiration);
    }

    [Fact]
    public async Task UpdateAsync_ShouldPersistStateWithoutExtendingExpiration()
    {
        var cache = new FakeDistributedCache();
        var repository = new ConnectionSessionRepository(cache);
        var createdAt = DateTime.UtcNow;
        var session = ConnectionSession.Create("session-1", "connection-1", "user-1", createdAt);
        await repository.SaveAsync(session);

        var expiresAt = session.ExpiresAt;
        session.Revoke(createdAt.AddMinutes(1));
        await repository.UpdateAsync(session);
        var result = await repository.GetByIdAsync(session.Id);

        Assert.NotNull(result);
        Assert.Equal(ConnectionSessionStatus.Revoked, result.Status);
        Assert.Equal(session.UpdatedAt, result.UpdatedAt);
        Assert.Equal(new DateTimeOffset(expiresAt), cache.LastSetOptions?.AbsoluteExpiration);
    }

    [Fact]
    public async Task GetByIdAsync_WhenSessionDoesNotExist_ShouldReturnNull()
    {
        var repository = new ConnectionSessionRepository(new FakeDistributedCache());

        var result = await repository.GetByIdAsync("missing-session");

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_WhenSessionExists_ShouldRemoveIt()
    {
        var cache = new FakeDistributedCache();
        var repository = new ConnectionSessionRepository(cache);
        var session = ConnectionSession.Create("session-1", "connection-1", "user-1", DateTime.UtcNow);
        await repository.SaveAsync(session);

        await repository.DeleteAsync(session.Id);
        var result = await repository.GetByIdAsync(session.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task RepositoryMethods_WhenArgumentsAreInvalid_ShouldThrow()
    {
        var repository = new ConnectionSessionRepository(new FakeDistributedCache());

        await Assert.ThrowsAsync<ArgumentNullException>(() => repository.SaveAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.GetByIdAsync(" "));
        await Assert.ThrowsAsync<ArgumentNullException>(() => repository.UpdateAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.DeleteAsync(" "));
    }
}
