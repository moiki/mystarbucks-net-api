using System.ComponentModel.DataAnnotations;

namespace Starbucks.Persistence.Options;

public sealed class ConnectionStringsOptions
{
    public const string SectionName = "ConnectionStrings";

    public string? DefaultConnection { get; init; }

    public string? PostgresDb { get; init; }

    public string GetActiveConnectionString()
    {
        if (!string.IsNullOrWhiteSpace(PostgresDb))
        {
            return PostgresDb;
        }

        if (!string.IsNullOrWhiteSpace(DefaultConnection))
        {
            return DefaultConnection;
        }

        throw new InvalidOperationException(
            "No connection string is configured. Configure 'ConnectionStrings:PostgresDb' " +
            "(recommended, e.g. via user secrets) or 'ConnectionStrings:DefaultConnection'.");
    }

    public bool UsePostgres() => !string.IsNullOrWhiteSpace(PostgresDb);
}
