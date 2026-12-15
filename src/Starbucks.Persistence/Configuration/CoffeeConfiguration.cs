using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Starbucks.Domain;

namespace Starbucks.Persistence.Configuration;

public class CoffeeConfiguration : IEntityTypeConfiguration<Coffee>
{
    public void Configure(EntityTypeBuilder<Coffee> builder)
    {
        builder.ToTable("Coffees");
        builder.HasKey(coffee => coffee.Id);

        builder.Property(coffee => coffee.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(coffee => coffee.Description)
            .HasMaxLength(500);

        builder.Property(coffee => coffee.Image)
            .HasMaxLength(500);

        builder.Property(coffee => coffee.Price)
            .IsRequired().HasPrecision(10, 2);

        builder.Property(coffee => coffee.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Global query filter: soft-deleted rows are never returned.
        builder.HasQueryFilter(coffee => coffee.IsActive);

        // Many-to-many: Coffee <-> Ingredient through CoffeeIngredients.
        builder.HasMany(coffee => coffee.Ingredients)
            .WithMany(ingredient => ingredient.Coffees)
            .UsingEntity<CoffeeIngredient>(
                join => join
                    .HasOne(coffeeIngredient => coffeeIngredient.Ingredient)
                    .WithMany()
                    .HasForeignKey(coffeeIngredient => coffeeIngredient.IngredientId),
                join => join
                    .HasOne(coffeeIngredient => coffeeIngredient.Coffee)
                    .WithMany()
                    .HasForeignKey(coffeeIngredient => coffeeIngredient.CoffeeId),
                join =>
                {
                    join.ToTable("CoffeeIngredients");
                    join.HasKey(coffeeIngredient => new
                    {
                        coffeeIngredient.CoffeeId,
                        coffeeIngredient.IngredientId
                    });

                    // Keep the join aligned with the soft-delete filters on both sides.
                    // Without this, soft-deleted coffees/ingredients can leave orphan join
                    // rows visible and EF warns because the required navigations are filtered.
                    join.HasQueryFilter(link =>
                        link.Coffee.IsActive &&
                        link.Ingredient.IsActive);
                });
    }
}
