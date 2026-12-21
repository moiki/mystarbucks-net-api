using Core.MediatOR.Contracts;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Commands;

public class CategoryUpdate
{
    public class Command : IRequest<Category?>
    {
        public required Guid Id { get; init; }
        public required string Name { get; init; }
        public string Description { get; init; } = string.Empty;
    }

    public class Handler(StarbucksDbContext db) : IRequestHandler<Command, Category?>
    {
        private readonly StarbucksDbContext _db = db;

        public async Task<Category?> Handle(Command request, CancellationToken ct)
        {
            var category = await _db.Categories.FindAsync([request.Id], ct);
            if (category is null)
            {
                return null;
            }

            category.ModifyName(request.Name);
            category.Description = request.Description;

            await _db.SaveChangesAsync(ct);

            return category;
        }
    }
}
