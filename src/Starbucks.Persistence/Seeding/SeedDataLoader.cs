using System;
using System.IO;
using System.Text.Json;
using Starbucks.Persistence.Seeding.Models;

namespace Starbucks.Persistence.Seeding;

internal static class SeedDataLoader
{
    private const string ResourceName = "Starbucks.Persistence.Seeding.SeedData.seed.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly Lazy<SeedData> Data = new(Load, isThreadSafe: true);

    public static SeedData Get() => Data.Value;

    private static SeedData Load()
    {
        var assembly = typeof(SeedDataLoader).Assembly;

        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded seed resource '{ResourceName}' was not found.");

        var seed = JsonSerializer.Deserialize<SeedData>(stream, JsonOptions)
            ?? throw new InvalidOperationException(
                $"Embedded seed resource '{ResourceName}' could not be deserialized.");

        return seed;
    }
}
