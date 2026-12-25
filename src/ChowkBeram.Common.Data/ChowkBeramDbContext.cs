using Microsoft.EntityFrameworkCore;

namespace ChowkBeram.Common.Data;

public abstract class ChowkBeramDbContext(DbContextOptions options) : DbContext(options)
{
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        base.SaveChangesAsync(cancellationToken);
}
