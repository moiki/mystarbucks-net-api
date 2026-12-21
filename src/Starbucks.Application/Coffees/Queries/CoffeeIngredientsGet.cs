using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Queries;

public class CoffeeIngredientsGet
{
    public class Query : IRequest<List<IngredientDto>?>
    {
        public required Guid CoffeeId { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, List<IngredientDto>?>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<List<IngredientDto>?> Handle(Query request, CancellationToken ct)
        {
            var coffeeExists = await _db.Coffees.AnyAsync(x => x.Id == request.CoffeeId, ct);
            if (!coffeeExists)
            {
                return null;
            }

            var ingredients = await _db.CoffeeIngredients
                .AsNoTracking()
                .Where(x => x.CoffeeId == request.CoffeeId)
                .Select(x => x.Ingredient)
                .ToListAsync(ct);

            return _mapper.Map<List<Ingredient>, List<IngredientDto>>(ingredients);
        }
    }
}
