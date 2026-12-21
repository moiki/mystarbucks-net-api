using Core.MediatOR.Contracts;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Commands;

public class CoffeeDelete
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
            var coffee = await _db.Coffees.FindAsync([request.Id], ct);
            if (coffee is null)
            {
                return false;
            }

            coffee.MarkAsDeleted();
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
