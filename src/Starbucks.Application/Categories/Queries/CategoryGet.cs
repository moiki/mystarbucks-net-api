using Core.MediatOR;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Queries;

public class CategoryGet
{
    public class Query : IRequest<List<Category>> { }

    public class Handler(StarbucksDbContext db) : IRequestHandler<Query, List<Category>>
    {
        private readonly StarbucksDbContext _db = db;

        public async Task<List<Category>> Handle(Query request, CancellationToken ct) =>
            await _db.Categories.AsNoTracking().ToListAsync(ct);
    }
}
