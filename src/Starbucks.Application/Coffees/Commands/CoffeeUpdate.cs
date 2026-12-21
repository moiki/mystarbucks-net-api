using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Commands;

public class CoffeeUpdate
{
    public enum UpdateStatus
    {
        Success,
        CoffeeNotFound,
        CategoryNotFound
    }

    public sealed record Result(UpdateStatus Status, CoffeeDto? Coffee = null);

    public class Command : IRequest<Result>
    {
        public required Guid Id { get; init; }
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
            var coffee = await _db.Coffees.FindAsync([request.Id], ct);
            if (coffee is null)
            {
                return new Result(UpdateStatus.CoffeeNotFound);
            }

            var categoryExists = await _db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct);
            if (!categoryExists)
            {
                return new Result(UpdateStatus.CategoryNotFound);
            }

            coffee.ModifyName(request.Name);
            coffee.Description = request.Description;
            coffee.Price = request.Price;
            coffee.Image = request.Image;
            coffee.CategoryId = request.CategoryId;

            await _db.SaveChangesAsync(ct);

            return new Result(UpdateStatus.Success, _mapper.Map<Coffee, CoffeeDto>(coffee));
        }
    }
}
