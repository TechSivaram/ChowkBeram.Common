using ChowkBeram.Common.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChowkBeram.Common.Tests;

public sealed class DataTests
{
    [Fact]
    [Trait("Database", "Postgres")]
    public async Task PostgresRoundTripsThroughRegisteredContext()
    {
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var services = new ServiceCollection();
        services.AddChowkBeramPostgres<TestContext>(config, "TestPostgres");
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TestContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("CREATE TEMP TABLE items (id uuid PRIMARY KEY, name text NOT NULL)");
        var id = Guid.NewGuid();
        db.Items.Add(new Item { Id = id, Name = "sample" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Equal("sample", await db.Items.Where(i => i.Id == id).Select(i => i.Name).SingleAsync());
        await transaction.RollbackAsync();
    }

    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        public DbSet<Item> Items => Set<Item>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var entity = modelBuilder.Entity<Item>().ToTable("items");
            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.Name).HasColumnName("name");
        }
    }

    private sealed class Item
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
    }
}
