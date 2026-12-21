using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Ingredients.Queries;

public class IngredientGet
{
    public class Query : IRequest<List<IngredientDto>> { }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, List<IngredientDto>>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<List<IngredientDto>> Handle(Query request, CancellationToken ct)
        {
            var ingredients = await _db.Ingredients.AsNoTracking().ToListAsync(ct);
            return _mapper.Map<List<Ingredient>, List<IngredientDto>>(ingredients);
        }
    }
}
