using System;

namespace Starbucks.Domain;

public class Category : BaseEntity
{
    public string Description { get; set; } = String.Empty;
    public ICollection<Coffee> Coffees { get; set; } = [];
}
