using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Ingredients.Queries;

public class IngredientGetById
{
    public class Query : IRequest<IngredientDto?>
    {
        public required Guid Id { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, IngredientDto?>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<IngredientDto?> Handle(Query request, CancellationToken ct)
        {
            var ingredient = await _db.Ingredients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id, ct);
            if (ingredient is null)
            {
                return null;
            }

            return _mapper.Map<Ingredient, IngredientDto>(ingredient);
        }
    }
}
