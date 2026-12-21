using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Ingredients.Commands;

public class IngredientCreate
{
    public class Command : IRequest<IngredientDto>
    {
        public required string Name { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Command, IngredientDto>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<IngredientDto> Handle(Command request, CancellationToken ct)
        {
            var ingredient = new Ingredient
            {
                Id = Guid.NewGuid(),
                Name = request.Name
            };

            _db.Ingredients.Add(ingredient);
            await _db.SaveChangesAsync(ct);

            return _mapper.Map<Ingredient, IngredientDto>(ingredient);
        }
    }
}
