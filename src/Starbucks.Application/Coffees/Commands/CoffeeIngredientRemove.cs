using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Commands;

public class CoffeeIngredientRemove
{
    public class Command : IRequest<bool?>
    {
        public required Guid CoffeeId { get; init; }
        public required Guid IngredientId { get; init; }
    }

    public class Handler(StarbucksDbContext db) : IRequestHandler<Command, bool?>
    {
        private readonly StarbucksDbContext _db = db;

        public async Task<bool?> Handle(Command request, CancellationToken ct)
        {
            var coffeeExists = await _db.Coffees.AnyAsync(x => x.Id == request.CoffeeId, ct);
            if (!coffeeExists)
            {
                return null;
            }

            var link = await _db.CoffeeIngredients
                .FirstOrDefaultAsync(x => x.CoffeeId == request.CoffeeId && x.IngredientId == request.IngredientId, ct);
            if (link is null)
            {
                return false;
            }

            _db.CoffeeIngredients.Remove(link);
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
