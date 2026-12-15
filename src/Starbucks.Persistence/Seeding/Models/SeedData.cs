using System;
using System.Collections.Generic;

namespace Starbucks.Persistence.Seeding.Models;

public sealed class SeedData
{
    public List<SeedCategory> Categories { get; init; } = [];
    public List<SeedIngredient> Ingredients { get; init; } = [];
    public List<SeedCoffee> Coffees { get; init; } = [];
}

public sealed class SeedCategory
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
}

public sealed class SeedIngredient
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}

public sealed class SeedCoffee
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
    public required decimal Price { get; init; }
    public string Image { get; init; } = string.Empty;
    public required Guid CategoryId { get; init; }
    public List<Guid> IngredientIds { get; init; } = [];
}
