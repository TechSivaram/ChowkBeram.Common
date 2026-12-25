using ChowkBeram.Common.Data;
using Microsoft.EntityFrameworkCore;

namespace ChowkBeram.Common.Tests;

public sealed class DataTests
{
    [Fact]
    public async Task DbContextCanPersistAndReadWithProvider()
    {
        await using var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        context.Items.Add(new TestItem { Name = "sample" });
        await context.SaveChangesAsync();

        Assert.Equal("sample", await context.Items.Select(x => x.Name).SingleAsync());
    }

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : ChowkBeramDbContext(options)
    {
        public DbSet<TestItem> Items => Set<TestItem>();
    }

    private sealed class TestItem
    {
        public int Id { get; set; }
        public required string Name { get; set; }
    }
}
