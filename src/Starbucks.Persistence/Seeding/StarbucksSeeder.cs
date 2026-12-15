using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Starbucks.Domain;
using Starbucks.Persistence.Seeding.Models;

namespace Starbucks.Persistence.Seeding;

public static class StarbucksSeeder
{
    private const int BatchSize = 500;

    public static void Seed(DbContext context)
    {
        SeedAsync(context).GetAwaiter().GetResult();
    }

    public static async Task SeedAsync(
        DbContext context,
        CancellationToken cancellationToken = default)
    {
        if (context is not StarbucksDbContext db)
        {
            throw new InvalidOperationException(
                $"{nameof(StarbucksSeeder)} requires a {nameof(StarbucksDbContext)} instance.");
        }

        var seed = SeedDataLoader.Get();

        if (seed.Categories.Count == 0 &&
            seed.Ingredients.Count == 0 &&
            seed.Coffees.Count == 0)
        {
            return;
        }

        var ownsTransaction = db.Database.CurrentTransaction is null;
        var transaction = ownsTransaction
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : db.Database.CurrentTransaction;

        try
        {
            await SeedCategoriesAsync(db, seed.Categories, cancellationToken);
            await SeedIngredientsAsync(db, seed.Ingredients, cancellationToken);
            await SeedCoffeesAsync(db, seed.Coffees, cancellationToken);
            await SeedCoffeeIngredientsAsync(db, seed.Coffees, cancellationToken);

            if (ownsTransaction && transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        finally
        {
            if (ownsTransaction && transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private static async Task SeedCategoriesAsync(
        StarbucksDbContext db,
        IReadOnlyCollection<SeedCategory> seedCategories,
        CancellationToken cancellationToken)
    {
        var existingIds = await GetExistingIdsAsync(
            db.Categories,
            seedCategories.Select(category => category.Id),
            cancellationToken);

        var missing = seedCategories
            .Where(category => !existingIds.Contains(category.Id))
            .Select(category => new Category
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            })
            .ToList();

        await InsertInBatchesAsync(db, missing, cancellationToken);
    }

    private static async Task SeedIngredientsAsync(
        StarbucksDbContext db,
        IReadOnlyCollection<SeedIngredient> seedIngredients,
        CancellationToken cancellationToken)
    {
        var existingIds = await GetExistingIdsAsync(
            db.Ingredients,
            seedIngredients.Select(ingredient => ingredient.Id),
            cancellationToken);

        var missing = seedIngredients
            .Where(ingredient => !existingIds.Contains(ingredient.Id))
            .Select(ingredient => new Ingredient
            {
                Id = ingredient.Id,
                Name = ingredient.Name
            })
            .ToList();

        await InsertInBatchesAsync(db, missing, cancellationToken);
    }

    private static async Task SeedCoffeesAsync(
        StarbucksDbContext db,
        IReadOnlyCollection<SeedCoffee> seedCoffees,
        CancellationToken cancellationToken)
    {
        var existingIds = await GetExistingIdsAsync(
            db.Coffees,
            seedCoffees.Select(coffee => coffee.Id),
            cancellationToken);

        var missing = seedCoffees
            .Where(coffee => !existingIds.Contains(coffee.Id))
            .Select(coffee => new Coffee
            {
                Id = coffee.Id,
                Name = coffee.Name,
                Description = coffee.Description,
                Price = coffee.Price,
                Image = coffee.Image,
                CategoryId = coffee.CategoryId
            })
            .ToList();

        await InsertInBatchesAsync(db, missing, cancellationToken);
    }

    private static async Task SeedCoffeeIngredientsAsync(
        StarbucksDbContext db,
        IReadOnlyCollection<SeedCoffee> seedCoffees,
        CancellationToken cancellationToken)
    {
        var seedPairs = seedCoffees
            .SelectMany(coffee => coffee.IngredientIds.Select(
                ingredientId => (CoffeeId: coffee.Id, IngredientId: ingredientId)))
            .Distinct()
            .ToList();

        if (seedPairs.Count == 0)
        {
            return;
        }

        var coffeeIds = seedPairs
            .Select(pair => pair.CoffeeId)
            .Distinct()
            .ToList();

        var existingPairs = await db.CoffeeIngredients
            .IgnoreQueryFilters()
            .Where(link => coffeeIds.Contains(link.CoffeeId))
            .Select(link => new { link.CoffeeId, link.IngredientId })
            .ToListAsync(cancellationToken);

        var existing = existingPairs
            .Select(pair => (pair.CoffeeId, pair.IngredientId))
            .ToHashSet();

        var missing = seedPairs
            .Where(pair => !existing.Contains(pair))
            .Select(pair => new CoffeeIngredient
            {
                CoffeeId = pair.CoffeeId,
                IngredientId = pair.IngredientId
            })
            .ToList();

        await InsertInBatchesAsync(db, missing, cancellationToken);
    }

    private static async Task<HashSet<Guid>> GetExistingIdsAsync<TEntity>(
        DbSet<TEntity> set,
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var idList = ids.Distinct().ToList();

        if (idList.Count == 0)
        {
            return [];
        }

        var existingIds = await set
            .IgnoreQueryFilters()
            .Where(entity => idList.Contains(entity.Id))
            .Select(entity => entity.Id)
            .ToListAsync(cancellationToken);

        return existingIds.ToHashSet();
    }

    private static async Task InsertInBatchesAsync<TEntity>(
        StarbucksDbContext db,
        IReadOnlyCollection<TEntity> entities,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        foreach (var batch in entities.Chunk(BatchSize))
        {
            db.AddRange(batch);
            await db.SaveChangesAsync(cancellationToken);

            // Keep memory and change-tracking cost bounded for large seeds.
            db.ChangeTracker.Clear();
        }
    }
}
