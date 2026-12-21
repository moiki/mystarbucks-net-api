using Core.MediatOR.Contracts;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Commands;

public class CategoryDelete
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
            var category = await _db.Categories.FindAsync([request.Id], ct);
            if (category is null)
            {
                return false;
            }

            category.MarkAsDeleted();
            await _db.SaveChangesAsync(ct);

            return true;
        }
    }
}
