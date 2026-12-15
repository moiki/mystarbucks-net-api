using System;
using Microsoft.VisualBasic.FileIO;

namespace Starbucks.Domain;

public abstract class BaseEntity
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public Boolean IsActive { get; set; } = true;

    public void ModifyName(string name)
    {
        if (String.IsNullOrEmpty(name.Trim()))
        {
            throw new ArgumentException("The name shouldn't be empty.");
        }
        Name = name;
    }

    public void MarkAsDeleted()
    {
        IsActive = false;
    }
}

public class Coffee : BaseEntity
{
    public string Description { get; set; } = String.Empty;
    public required decimal Price { get; set; }
    public string Image { get; set; } = String.Empty;

    public Category? Category { get; set; }

    public required Guid CategoryId { get; set; }

    public ICollection<Ingredient> Ingredients { get; set; } = [];
}
