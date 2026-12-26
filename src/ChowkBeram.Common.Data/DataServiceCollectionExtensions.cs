using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChowkBeram.Common.Data;

public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramPostgres<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection")
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString(connectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{connectionStringName}' is not configured.");

        services.AddDbContext<TContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
