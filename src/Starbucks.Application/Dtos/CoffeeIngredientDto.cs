namespace Starbucks.Application.Dtos;

/// <summary>
/// Represents the relationship between a coffee and an ingredient.
/// </summary>
public sealed record CoffeeIngredientDto
{
    /// <summary>
    /// Gets the coffee identifier.
    /// </summary>
    public Guid? CoffeeId { get; init; }

    /// <summary>
    /// Gets the ingredient identifier.
    /// </summary>
    public Guid? IngredientId { get; init; }
}
