using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.EntityFrameworkCore;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Coffees.Queries;

public class CoffeeGet
{
    public class Query : IRequest<List<CoffeeDto>> { }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Query, List<CoffeeDto>>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<List<CoffeeDto>> Handle(Query request, CancellationToken ct)
        {
            var coffees = await _db.Coffees.AsNoTracking().ToListAsync(ct);
            return _mapper.Map<List<Coffee>, List<CoffeeDto>>(coffees);
        }
    }
}
