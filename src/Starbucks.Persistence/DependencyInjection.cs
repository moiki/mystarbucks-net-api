using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Starbucks.Persistence.Options;
using Starbucks.Persistence.Seeding;

namespace Starbucks.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<ConnectionStringsOptions>()
            .Bind(configuration.GetSection(ConnectionStringsOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.PostgresDb)
                           || !string.IsNullOrWhiteSpace(options.DefaultConnection),
                "A connection string is required. Configure 'ConnectionStrings:PostgresDb' " +
                "(recommended, e.g. via user secrets) or 'ConnectionStrings:DefaultConnection'.")
            .ValidateOnStart();

        services.AddDbContext<StarbucksDbContext>((serviceProvider, options) =>
        {
            var connectionStrings = serviceProvider
                .GetRequiredService<IOptions<ConnectionStringsOptions>>()
                .Value;
            var connectionString = connectionStrings.GetActiveConnectionString();

            if (connectionStrings.UsePostgres())
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(connectionString);
            }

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
