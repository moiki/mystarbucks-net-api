using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Starbucks.Persistence.Seeding;

namespace Starbucks.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (String.IsNullOrEmpty(connectionString)) {
            throw new InvalidOperationException(
                $"Connection string 'DefaultConnection' is not configured. {connectionString}");
        }

        services.AddDbContext<StarbucksDbContext>(options =>
        {
            options.UseSqlite(connectionString);

            // The seed runs when the database is created or migrated. In production
            // migrations + seed are executed by the CI/CD pipeline, not at startup.
            options.UseStarbucksSeeding();
        });

        return services;
    }

    public static async Task InitializePersistenceAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StarbucksDbContext>();

        // Applies pending migrations and then invokes UseAsyncSeeding.
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
