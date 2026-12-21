namespace Starbucks.Application.Dtos;

/// <summary>
/// Represents an ingredient in API responses.
/// </summary>
public sealed record IngredientDto
{
    /// <summary>
    /// Gets the unique identifier of the ingredient.
    /// </summary>
    public Guid? Id { get; init; }

    /// <summary>
    /// Gets the display name of the ingredient.
    /// </summary>
    public string? Name { get; init; }
}
