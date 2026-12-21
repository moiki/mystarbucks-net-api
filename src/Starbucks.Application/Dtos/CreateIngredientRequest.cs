using System.ComponentModel.DataAnnotations;

namespace Starbucks.Application.Dtos;

/// <summary>
/// Request payload for creating an ingredient.
/// </summary>
public sealed record CreateIngredientRequest
{
    /// <summary>
    /// Gets the display name of the ingredient.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public required string Name { get; init; }
}
