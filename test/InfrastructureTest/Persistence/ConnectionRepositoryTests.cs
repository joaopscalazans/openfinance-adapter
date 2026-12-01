using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Repositories;

namespace InfrastructureTest.Persistence;

public class ConnectionRepositoryTests
{
    [Fact]
    public async Task AddAsync_WhenConnectionIsPending_ShouldPersistConnection()
    {
        await using var factory = new SqliteDbContextFactory();
        var createdAt = new DateTime(2026, 11, 24, 15, 0, 0, DateTimeKind.Utc);
        var connection = Connection.Create("user-123", createdAt);
        var id = connection.Id;

        await using (var writeContext = factory.CreateContext())
        {
            var repository = new ConnectionRepository(writeContext);
            var result = await repository.AddAsync(connection);

            Assert.Equal(id, result.Id);
        }

        await using var readContext = factory.CreateContext();
        var readRepository = new ConnectionRepository(readContext);
        var persisted = await readRepository.GetByIdAsync(id);

        Assert.NotNull(persisted);
        Assert.Equal(id, persisted.Id);
        Assert.Equal("user-123", persisted.UserId);
        Assert.Equal(ConnectionStatus.Pending, persisted.Status);
        Assert.Null(persisted.FinancialInstitutionId);
        Assert.Null(persisted.ProviderId);
        Assert.Null(persisted.ExternalConnectionId);
        Assert.Equal(createdAt, persisted.CreatedAt);
        Assert.Equal(createdAt, persisted.UpdatedAt);
    }

    [Fact]
    public async Task AddAsync_WhenConnectionIsActivated_ShouldPersistProviderAndInstitutionFields()
    {
        await using var factory = new SqliteDbContextFactory();
        var createdAt = new DateTime(2026, 11, 24, 15, 0, 0, DateTimeKind.Utc);
        var updatedAt = createdAt.AddMinutes(5);
        var connection = Connection.Create("user-456", createdAt);
        var id = connection.Id;
        connection.SetProviderDetails("pluggy", "inst-001", createdAt.AddMinutes(2));
        connection.Activate("item-789", updatedAt);

        await using (var writeContext = factory.CreateContext())
        {
            var repository = new ConnectionRepository(writeContext);
            await repository.AddAsync(connection);
        }

        await using var readContext = factory.CreateContext();
        var readRepository = new ConnectionRepository(readContext);
        var persisted = await readRepository.GetByIdAsync(id);

        Assert.NotNull(persisted);
        Assert.Equal(ConnectionStatus.Active, persisted.Status);
        Assert.Equal("pluggy", persisted.ProviderId);
        Assert.Equal("item-789", persisted.ExternalConnectionId);
        Assert.Equal("inst-001", persisted.FinancialInstitutionId);
        Assert.Equal(createdAt, persisted.CreatedAt);
        Assert.Equal(updatedAt, persisted.UpdatedAt);
    }

    [Fact]
    public async Task AddAsync_WhenConnectionIsNull_ShouldThrowArgumentNullException()
    {
        await using var factory = new SqliteDbContextFactory();
        await using var context = factory.CreateContext();
        var repository = new ConnectionRepository(context);

        await Assert.ThrowsAsync<ArgumentNullException>(() => repository.AddAsync(null!));
    }

    [Fact]
    public async Task GetByIdAsync_WhenConnectionExists_ShouldReturnPersistedConnection()
    {
        await using var factory = new SqliteDbContextFactory();
        var createdAt = new DateTime(2026, 11, 24, 16, 0, 0, DateTimeKind.Utc);
        var connection = Connection.Create("user-get", createdAt);
        var id = connection.Id;

        await using (var seedContext = factory.CreateContext())
        {
            seedContext.Connections.Add(connection);
            await seedContext.SaveChangesAsync();
        }

        await using var readContext = factory.CreateContext();
        var repository = new ConnectionRepository(readContext);
        var result = await repository.GetByIdAsync(id);

        Assert.NotNull(result);
        Assert.Equal(id, result.Id);
        Assert.Equal("user-get", result.UserId);
        Assert.Equal(ConnectionStatus.Pending, result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_WhenConnectionDoesNotExist_ShouldReturnNull()
    {
        await using var factory = new SqliteDbContextFactory();
        await using var context = factory.CreateContext();
        var repository = new ConnectionRepository(context);

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_WhenConnectionExists_ShouldRemoveFromDatabase()
    {
        await using var factory = new SqliteDbContextFactory();
        var createdAt = new DateTime(2026, 11, 24, 16, 30, 0, DateTimeKind.Utc);
        var connection = Connection.Create("user-delete", createdAt);
        var id = connection.Id;

        await using (var seedContext = factory.CreateContext())
        {
            seedContext.Connections.Add(connection);
            await seedContext.SaveChangesAsync();
        }

        await using (var deleteContext = factory.CreateContext())
        {
            var repository = new ConnectionRepository(deleteContext);
            await repository.DeleteAsync(id);
        }

        await using var verifyContext = factory.CreateContext();
        var verifyRepository = new ConnectionRepository(verifyContext);
        var deleted = await verifyRepository.GetByIdAsync(id);

        Assert.Null(deleted);
    }

    [Fact]
    public async Task DeleteAsync_WhenConnectionDoesNotExist_ShouldNotThrow()
    {
        await using var factory = new SqliteDbContextFactory();
        await using var context = factory.CreateContext();
        var repository = new ConnectionRepository(context);

        var exception = await Record.ExceptionAsync(() => repository.DeleteAsync(Guid.NewGuid()));

        Assert.Null(exception);
    }
}
