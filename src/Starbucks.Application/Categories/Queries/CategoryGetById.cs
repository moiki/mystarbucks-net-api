using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Queries;

public class CategoryGetById
{
    public class Query : IRequest<CategoryDto?>
    {
        public required Guid Id { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, CategoryDto?>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<CategoryDto?> Handle(Query request, CancellationToken ct)
        {
            var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id, ct);
            if (category is null)
            {
                return null;
            }

            return _mapper.Map<Category, CategoryDto>(category);
        }
    }
}
