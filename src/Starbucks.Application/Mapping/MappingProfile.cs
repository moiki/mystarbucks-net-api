using Core.Mappy.Configuration;
using Core.Mappy.Interfaces;
using Starbucks.Application.Dtos;
using Starbucks.Domain;

namespace Starbucks.Application.Mapping;

public class MappingProfile : IMappingProfile
{
    public void Configure(IMapper mapper)
    {
        mapper.CreateMap<Category, CategoryDto>(cfg =>
        {
            cfg.Map<Guid?>(x => x.Id, x => x.Id);
            cfg.Map<string?>(x => x.Name, x => x.Name);
            cfg.Map<string?>(x => x.Description, x => x.Description);
        });

        mapper.CreateMap<Coffee, CoffeeDto>(cfg =>
        {
            cfg.Map<Guid?>(x => x.Id, x => x.Id);
            cfg.Map<string?>(x => x.Name, x => x.Name);
            cfg.Map<string?>(x => x.Description, x => x.Description);
            cfg.Map<decimal?>(x => x.Price, x => x.Price);
            cfg.Map<string?>(x => x.Image, x => x.Image);
            cfg.Map<Guid?>(x => x.CategoryId, x => x.CategoryId);
        });

        mapper.CreateMap<Ingredient, IngredientDto>(cfg =>
        {
            cfg.Map<Guid?>(x => x.Id, x => x.Id);
            cfg.Map<string?>(x => x.Name, x => x.Name);
        });

        mapper.CreateMap<CoffeeIngredient, CoffeeIngredientDto>(cfg =>
        {
            cfg.Map<Guid?>(x => x.CoffeeId, x => x.CoffeeId);
            cfg.Map<Guid?>(x => x.IngredientId, x => x.IngredientId);
        });
    }
}
