using System;

namespace Starbucks.Domain;

public class CoffeeIngredient
{
    public Guid CoffeeId { get; set; }
    public Coffee Coffee { get; set; } = null!;

    public Guid IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;
}
