using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Starbucks.Domain;

namespace Starbucks.Persistence.Configuration;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(category => category.Id);

        builder.Property(category => category.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(category => category.Description)
            .HasMaxLength(500);

        builder.Property(category => category.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasMany(c => c.Coffees)
        .WithOne(co => co.Category)
        .HasForeignKey(coff => coff.CategoryId).IsRequired().OnDelete(DeleteBehavior.Cascade);

        // Global query filter: soft-deleted rows are never returned.
        builder.HasQueryFilter(category => category.IsActive);
    }
}
