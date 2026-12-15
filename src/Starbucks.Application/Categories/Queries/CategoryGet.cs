using Core.MediatOR;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Queries;

public class CategoryGet
{
    public class Query: IRequest<List<CategoryDto>> {}
    public class Handler(StarbucksDbContext db) : IRequestHandler<Query, List<CategoryDto>>
    {
        private readonly StarbucksDbContext _db = db;
        public async Task<List<CategoryDto>> Handle(Query request, CancellationToken ct) =>
            await _db.Categories.Select(x => new CategoryDto { Id = x.Id, Name = x.Name, Description = x.Description, }).ToListAsync();
    }
}
