using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class OpenFinanceDbContext : DbContext
{
    public OpenFinanceDbContext(DbContextOptions<OpenFinanceDbContext> options) : base(options)
    {
    }

    public DbSet<Connection> Connections => Set<Connection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OpenFinanceDbContext).Assembly);
    }
}
