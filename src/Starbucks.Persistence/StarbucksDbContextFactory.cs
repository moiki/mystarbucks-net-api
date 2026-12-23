using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Starbucks.Persistence.Options;
using Starbucks.Persistence.Seeding;

namespace Starbucks.Persistence;

public class StarbucksDbContextFactory : IDesignTimeDbContextFactory<StarbucksDbContext>
{
    public StarbucksDbContext CreateDbContext(string[] args)
    {
        var connectionStrings = new ConnectionStringsOptions
        {
            PostgresDb = Environment.GetEnvironmentVariable("ConnectionStrings__PostgresDb"),
            DefaultConnection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
        };

        string connectionString;
        bool usePostgres;

        if (connectionStrings.UsePostgres() || !string.IsNullOrWhiteSpace(connectionStrings.DefaultConnection))
        {
            connectionString = connectionStrings.GetActiveConnectionString();
            usePostgres = connectionStrings.UsePostgres();
        }
        else
        {
            // Keep design-time tooling and the API pointing to the same SQLite file.
            var databasePath = Path.Combine(
                FindRepositoryRoot(),
                "src",
                "Starbucks.Api",
                "starbucks.db");

            connectionString = $"Data Source={databasePath}";
            usePostgres = false;
        }

        var optionsBuilder = new DbContextOptionsBuilder<StarbucksDbContext>();

        if (usePostgres)
        {
            optionsBuilder.UseNpgsql(connectionString);
        }
        else
        {
            optionsBuilder.UseSqlite(connectionString);
        }

        optionsBuilder.UseStarbucksSeeding();

        return new StarbucksDbContext(optionsBuilder.Options);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Starbucks.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
