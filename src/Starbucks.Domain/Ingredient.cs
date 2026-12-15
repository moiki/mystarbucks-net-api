using System;

namespace Starbucks.Domain;

public class Ingredient : BaseEntity
{
    public ICollection<Coffee> Coffees { get; set; } = [];
}
