using Core.MediatOR.Contracts;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Commands;

public class CategoryCreate
{
    public class Command : IRequest<Category>
    {
        public required string Name { get; init; }
        public string Description { get; init; } = string.Empty;
    }

    public class Handler(StarbucksDbContext db) : IRequestHandler<Command, Category>
    {
        private readonly StarbucksDbContext _db = db;

        public async Task<Category> Handle(Command request, CancellationToken ct)
        {
            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description
            };

            _db.Categories.Add(category);
            await _db.SaveChangesAsync(ct);

            return category;
        }
    }
}
