using Microsoft.EntityFrameworkCore;

namespace Starbucks.Persistence.Seeding;

public static class StarbucksSeedingExtensions
{
    /// <summary>
    /// Registers the Starbucks seed to run whenever the database is created or migrated.
    /// EF Core wraps the delegate with the migration lock, so it is safe for concurrent
    /// application instances.
    /// </summary>
    public static DbContextOptionsBuilder UseStarbucksSeeding(
        this DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSeeding((context, _) => StarbucksSeeder.Seed(context));
        optionsBuilder.UseAsyncSeeding((context, _, cancellationToken) =>
            StarbucksSeeder.SeedAsync(context, cancellationToken));

        return optionsBuilder;
    }

    public static DbContextOptionsBuilder<TContext> UseStarbucksSeeding<TContext>(
        this DbContextOptionsBuilder<TContext> optionsBuilder)
        where TContext : DbContext
    {
        ((DbContextOptionsBuilder)optionsBuilder).UseStarbucksSeeding();
        return optionsBuilder;
    }
}
