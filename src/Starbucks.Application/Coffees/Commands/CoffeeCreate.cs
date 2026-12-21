using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Commands;

public class CoffeeCreate
{
    public enum CreateStatus
    {
        Success,
        CategoryNotFound
    }

    public sealed record Result(CreateStatus Status, CoffeeDto? Coffee = null);

    public class Command : IRequest<Result>
    {
        public required string Name { get; init; }
        public string Description { get; init; } = string.Empty;
        public required decimal Price { get; init; }
        public string Image { get; init; } = string.Empty;
        public required Guid CategoryId { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Command, Result>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<Result> Handle(Command request, CancellationToken ct)
        {
            var categoryExists = await _db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct);
            if (!categoryExists)
            {
                return new Result(CreateStatus.CategoryNotFound);
            }

            var coffee = new Coffee
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                Image = request.Image,
                CategoryId = request.CategoryId
            };

            _db.Coffees.Add(coffee);
            await _db.SaveChangesAsync(ct);

            return new Result(CreateStatus.Success, _mapper.Map<Coffee, CoffeeDto>(coffee));
        }
    }
}
