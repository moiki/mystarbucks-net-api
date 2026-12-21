using System.ComponentModel.DataAnnotations;

namespace Starbucks.Application.Dtos;

/// <summary>
/// Request payload for relating an ingredient to a coffee.
/// </summary>
public sealed record AddCoffeeIngredientRequest
{
    /// <summary>
    /// Gets the ingredient identifier to relate to the coffee.
    /// </summary>
    [Required]
    public required Guid IngredientId { get; init; }
}
