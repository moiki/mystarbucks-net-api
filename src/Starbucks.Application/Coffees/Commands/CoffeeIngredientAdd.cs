using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Commands;

public class CoffeeIngredientAdd
{
    public enum AddStatus
    {
        Added,
        AlreadyExists,
        CoffeeNotFound,
        IngredientNotFound
    }

    public sealed record Result(AddStatus Status, CoffeeIngredientDto? Link = null);

    public class Command : IRequest<Result>
    {
        public required Guid CoffeeId { get; init; }
        public required Guid IngredientId { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Command, Result>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<Result> Handle(Command request, CancellationToken ct)
        {
            var coffeeExists = await _db.Coffees.AnyAsync(x => x.Id == request.CoffeeId, ct);
            if (!coffeeExists)
            {
                return new Result(AddStatus.CoffeeNotFound);
            }

            var ingredientExists = await _db.Ingredients.AnyAsync(x => x.Id == request.IngredientId, ct);
            if (!ingredientExists)
            {
                return new Result(AddStatus.IngredientNotFound);
            }

            var existing = await _db.CoffeeIngredients
                .FirstOrDefaultAsync(x => x.CoffeeId == request.CoffeeId && x.IngredientId == request.IngredientId, ct);
            if (existing is not null)
            {
                return new Result(AddStatus.AlreadyExists, _mapper.Map<CoffeeIngredient, CoffeeIngredientDto>(existing));
            }

            var link = new CoffeeIngredient
            {
                CoffeeId = request.CoffeeId,
                IngredientId = request.IngredientId
            };

            _db.CoffeeIngredients.Add(link);
            await _db.SaveChangesAsync(ct);

            return new Result(AddStatus.Added, _mapper.Map<CoffeeIngredient, CoffeeIngredientDto>(link));
        }
    }
}
