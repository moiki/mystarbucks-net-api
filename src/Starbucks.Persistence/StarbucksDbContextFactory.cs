using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Starbucks.Persistence.Seeding;

namespace Starbucks.Persistence;

public class StarbucksDbContextFactory : IDesignTimeDbContextFactory<StarbucksDbContext>
{
    public StarbucksDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Keep design-time tooling and the API pointing to the same SQLite file.
            var databasePath = Path.Combine(
                FindRepositoryRoot(),
                "src",
                "Starbucks.Api",
                "starbucks.db");

            connectionString = $"Data Source={databasePath}";
        }

        var options = new DbContextOptionsBuilder<StarbucksDbContext>()
            .UseSqlite(connectionString)
            .UseStarbucksSeeding()
            .Options;

        return new StarbucksDbContext(options);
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
