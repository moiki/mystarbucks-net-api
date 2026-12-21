using System.ComponentModel.DataAnnotations;

namespace Starbucks.Application.Dtos;

/// <summary>
/// Request payload for updating a coffee.
/// </summary>
public sealed record UpdateCoffeeRequest
{
    /// <summary>
    /// Gets the display name of the coffee.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public required string Name { get; init; }

    /// <summary>
    /// Gets the description of the coffee.
    /// </summary>
    [MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Gets the price of the coffee.
    /// </summary>
    [Range(0.01, 99999999.99)]
    public required decimal Price { get; init; }

    /// <summary>
    /// Gets the image URL or path of the coffee.
    /// </summary>
    [MaxLength(500)]
    public string Image { get; init; } = string.Empty;

    /// <summary>
    /// Gets the category identifier for the coffee.
    /// </summary>
    [Required]
    public required Guid CategoryId { get; init; }
}
