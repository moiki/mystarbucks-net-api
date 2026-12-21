using Core.MediatOR.Contracts;
using Starbucks.Persistence;

namespace Starbucks.Application.Ingredients.Commands;

public class IngredientDelete
{
    public class Command : IRequest<bool>
    {
        public required Guid Id { get; init; }
    }

    public class Handler(StarbucksDbContext db) : IRequestHandler<Command, bool>
    {
        private readonly StarbucksDbContext _db = db;

        public async Task<bool> Handle(Command request, CancellationToken ct)
        {
            var ingredient = await _db.Ingredients.FindAsync([request.Id], ct);
            if (ingredient is null)
            {
                return false;
            }

            ingredient.MarkAsDeleted();
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
