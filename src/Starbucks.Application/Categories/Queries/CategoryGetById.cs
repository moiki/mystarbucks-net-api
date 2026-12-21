using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Queries;

public class CategoryGetById
{
    public class Query : IRequest<Category?>
    {
        public required Guid Id { get; init; }
    }

    public class Handler(StarbucksDbContext db) : IRequestHandler<Query, Category?>
    {
        private readonly StarbucksDbContext _db = db;

        public async Task<Category?> Handle(Query request, CancellationToken ct) =>
            await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id, ct);
    }
}
