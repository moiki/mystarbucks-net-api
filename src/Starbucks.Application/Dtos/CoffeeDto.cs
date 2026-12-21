namespace Starbucks.Application.Dtos;

/// <summary>
/// Represents a coffee in API responses.
/// </summary>
public sealed record CoffeeDto
{
    /// <summary>
    /// Gets the unique identifier of the coffee.
    /// </summary>
    public Guid? Id { get; init; }

    /// <summary>
    /// Gets the display name of the coffee.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the description of the coffee.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the price of the coffee.
    /// </summary>
    public decimal? Price { get; init; }

    /// <summary>
    /// Gets the image URL or path of the coffee.
    /// </summary>
    public string? Image { get; init; }

    /// <summary>
    /// Gets the identifier of the category the coffee belongs to.
    /// </summary>
    public Guid? CategoryId { get; init; }
}
