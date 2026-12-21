using System.ComponentModel.DataAnnotations;

namespace Starbucks.Application.Dtos;

/// <summary>
/// Represents the data required to update a category.
/// </summary>
public sealed record UpdateCategoryRequest
{
    /// <summary>
    /// Gets the display name of the category.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public required string Name { get; init; }

    /// <summary>
    /// Gets the description of the category.
    /// </summary>
    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;
}
