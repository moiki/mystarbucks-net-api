using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Starbucks.Application.Dtos;
using Starbucks.Domain;
using Starbucks.Persistence;

namespace Starbucks.Application.Categories.Commands;

public class CategoryCreate
{
    public class Command : IRequest<CategoryDto>
    {
        public required string Name { get; init; }
        public string Description { get; init; } = string.Empty;
    }

    public class Handler(StarbucksDbContext db, IMapper mapper) : IRequestHandler<Command, CategoryDto>
    {
        private readonly StarbucksDbContext _db = db;
        private readonly IMapper _mapper = mapper;

        public async Task<CategoryDto> Handle(Command request, CancellationToken ct)
        {
            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description
            };

            _db.Categories.Add(category);
            await _db.SaveChangesAsync(ct);

            return _mapper.Map<Category, CategoryDto>(category);
        }
    }
}
