using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Starbucks.Domain;

namespace Starbucks.Persistence.Configuration;

public class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable("Ingredients");
        builder.HasKey(ingredient => ingredient.Id);

        builder.Property(ingredient => ingredient.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ingredient => ingredient.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Global query filter: soft-deleted rows are never returned.
        builder.HasQueryFilter(ingredient => ingredient.IsActive);
    }
}
