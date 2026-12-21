using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Queries;

public class CoffeeGetById
{
    public class Query : IRequest<CoffeeDto?>
    {
        public required Guid Id { get; init; }
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, CoffeeDto?>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<CoffeeDto?> Handle(Query request, CancellationToken ct)
        {
            var coffee = await _db.Coffees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id, ct);
            if (coffee is null)
            {
                return null;
            }

            return _mapper.Map<Coffee, CoffeeDto>(coffee);
        }
    }
}
