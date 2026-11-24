using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureTest.Persistence;

internal sealed class SqliteDbContextFactory : IDisposable, IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<OpenFinanceDbContext> _options;

    public SqliteDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<OpenFinanceDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public OpenFinanceDbContext CreateContext() => new(_options);

    public void Dispose() => _connection.Dispose();

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
