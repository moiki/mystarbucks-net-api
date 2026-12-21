namespace Starbucks.Application.Dtos;

/// <summary>
/// Represents a category in API responses.
/// </summary>
public sealed record CategoryDto
{
    /// <summary>
    /// Gets the unique identifier of the category.
    /// </summary>
    public Guid? Id { get; init; }

    /// <summary>
    /// Gets the display name of the category.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the description of the category.
    /// </summary>
    public string? Description { get; init; }
}
