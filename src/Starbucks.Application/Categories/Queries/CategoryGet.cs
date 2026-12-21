using Core.Mappy.Interfaces;
using Core.MediatOR;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Queries;

public class CategoryGet
{
    public class Query : IRequest<List<CategoryDto>> { }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, List<CategoryDto>>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<List<CategoryDto>> Handle(Query request, CancellationToken ct)
        {
            var categories = await _db.Categories.AsNoTracking().ToListAsync(ct);
            return _mapper.Map<List<Category>, List<CategoryDto>>(categories);
        }
    }
}
